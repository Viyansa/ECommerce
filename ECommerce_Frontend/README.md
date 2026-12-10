# EcommerceFrontend

This project was generated using [Angular CLI](https://github.com/angular/angular-cli) version 21.2.29.

## Development server

To start a local development server, run:

```bash
ng serve
```

Once the server is running, open your browser and navigate to `http://localhost:4200/`. The application will automatically reload whenever you modify any of the source files.

## Code scaffolding

Angular CLI includes powerful code scaffolding tools. To generate a new component, run:

```bash
ng generate component component-name
```

For a complete list of available schematics (such as `components`, `directives`, or `pipes`), run:

```bash
ng generate --help
```

## Building

To build the project run:

```bash
ng build
```

This will compile your project and store the build artifacts in the `dist/` directory. By default, the production build optimizes your application for performance and speed.

## Running unit tests

To execute unit tests with the [Vitest](https://vitest.dev/) test runner, use the following command:

```bash
ng test
```

## Customer checkout and orders

Customers can review their cart, place an order from `/checkout`, and view the
result at `/order-confirmation/:id`. Order history and details are available at
`/my-orders` and `/my-orders/:id`. Checkout sends the formatted delivery
address to the backend, then records a simulated payment using the returned
order total. Payment attempts can be retried from confirmation or order details.
The existing `/orders` page remains the admin order-management page.

The frontend uses the `/api` proxy configured in `proxy.conf.json`; the local
backend is expected at `http://localhost:5022`.

## Running end-to-end tests

For end-to-end (e2e) testing, run:

```bash
ng e2e
```

Angular CLI does not come with an end-to-end testing framework by default. You can choose one that suits your needs.

## Additional Resources

For more information on using the Angular CLI, including detailed command references, visit the [Angular CLI Overview and Command Reference](https://angular.dev/tools/cli) page.
