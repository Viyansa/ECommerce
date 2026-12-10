import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';

const phonePattern = /^\+?[1-9]\d{9,14}$/;
const postalCodePattern = /^[A-Za-z0-9][A-Za-z0-9 -]{2,9}$/;

export const nonEmptyTextValidator: ValidatorFn = (
  control: AbstractControl,
): ValidationErrors | null => {
  const value = String(control.value ?? '');
  return value.trim().length === 0 ? { nonEmpty: true } : null;
};

export const phoneNumberValidator: ValidatorFn = (
  control: AbstractControl,
): ValidationErrors | null => {
  const value = String(control.value ?? '').trim();
  return value && !phonePattern.test(value) ? { phoneNumber: true } : null;
};

export const postalCodeValidator: ValidatorFn = (
  control: AbstractControl,
): ValidationErrors | null => {
  const value = String(control.value ?? '').trim();
  return value && !postalCodePattern.test(value) ? { postalCode: true } : null;
};
