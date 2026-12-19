# Web

This project was generated using [Angular CLI](https://github.com/angular/angular-cli) version 22.3.2.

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

## Code style

CI runs both checks and fails the build if either one fails:

```bash
npm run lint          # ESLint: angular-eslint + typescript-eslint, incl. template accessibility
npm run format:check  # Prettier; `npm run format` fixes
```

- **EditorConfig**: `ui/web/.editorconfig` sets 2-space indentation and inherits charset, final newline and trailing whitespace from the repo-root `.editorconfig`. Prettier reads these files, so `format:check` enforces them.
- **Line endings**: Prettier uses `endOfLine: auto`. Git normalises them through `.gitattributes`, so CRLF checkouts on Windows still pass.
- **Tailwind**: `prettier-plugin-tailwindcss` sorts classes. `eslint-config-prettier` turns off any ESLint rule that would conflict with Prettier.

## UI structure

```
src/app/
  core/                         app-wide services and interceptors (runtime config, correlation id)
  features/<name>/<name>.ts     routed pages, lazy-loaded via default export
  shared/components/
    page-layout.ts              header + <main> + footer; rendered once in app.html
    page-footer.ts
    navigation/
      nav-items.ts              single list of links used by desktop and mobile nav
      nav-bar-brand.ts
      desktop/                  tab bar (md and up)
      mobile/                   hamburger menu (below md)
```

To add a page: create `features/<name>/<name>.ts` with a default-exported component, add a lazy route in `app.routes.ts`, and add it to `NAV_ITEMS` if it belongs in the nav.

Styling uses Angular Material (M3, `src/styles.scss`) plus Tailwind v4 (`src/tailwind.css`). Material system tokens are mapped to Tailwind colours (`bg-surface`, `text-primary`, …), so light/dark mode stays in sync. Roboto is self-hosted via `@fontsource`, so no external font CDN is used.

## Running end-to-end tests

For end-to-end (e2e) testing, run:

```bash
ng e2e
```

Angular CLI does not come with an end-to-end testing framework by default. You can choose one that suits your needs.

## Additional Resources

For more information on using the Angular CLI, including detailed command references, visit the [Angular CLI Overview and Command Reference](https://angular.dev/tools/cli) page.
