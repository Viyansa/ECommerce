import { HttpErrorResponse } from '@angular/common/http';
import { Observable, OperatorFunction, catchError, throwError } from 'rxjs';

export function getApiErrorMessage(error: unknown): string {
  if (!(error instanceof HttpErrorResponse)) {
    return error instanceof Error ? error.message : 'Something went wrong.';
  }

  if (error.status === 0) {
    return 'Cannot reach the API. Check that the backend is running at http://localhost:5022.';
  }

  const body: unknown = error.error;
  if (typeof body === 'object' && body !== null) {
    const detail = Reflect.get(body, 'detail');
    const title = Reflect.get(body, 'title');
    const errors = Reflect.get(body, 'errors');

    if (typeof detail === 'string') {
      return detail;
    }

    if (typeof errors === 'object' && errors !== null) {
      const messages = Object.values(errors as Record<string, unknown>)
        .flatMap((value) => (Array.isArray(value) ? value : [value]))
        .filter((value): value is string => typeof value === 'string');
      if (messages.length > 0) {
        return messages.join(' ');
      }
    }

    if (typeof title === 'string') {
      return title;
    }
  }

  return `The API request failed (${error.status}).`;
}

export function handleApiError<T>(): OperatorFunction<T, T> {
  return (source: Observable<T>) =>
    source.pipe(
      catchError((error: unknown) =>
        throwError(() => new Error(getApiErrorMessage(error))),
      ),
    );
}
