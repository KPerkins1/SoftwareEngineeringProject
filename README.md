# SoftwareEngineeringProject

This project was generated using [Angular CLI](https://github.com/angular/angular-cli) version 22.2.5.

## Development server

To start a local development server, run:

```bash
ng serve
```

Once the server is running, open your browser and navigate to `http://localhost:4200/`. The application will automatically reload whenever you modify any of the source files.

## Accounts and login

Start the authentication API in a separate terminal:

```powershell
dotnet run --project backend/AuthApi/AuthApi.csproj --urls http://localhost:5000
```

Then start Angular with `npm start` and open `http://localhost:4200/`. Create
an account from the sign-in page, or use `demo@example.com` with password
`Password123!` to sign in.

Accounts are stored in the local SQLite database (`ctf.db`) and the API applies
its EF Core migrations at startup. The demo account is seeded automatically.
Signed-in users can open their account details from the Account button, available
alongside the Leaderboard button on the workspace, leaderboard, and account pages.
Public signups are Players. Admins can create Instructor and Admin accounts from
the account page.

## CTF management

Instructors and Admins can create CTF events and upload challenge files from the
CTF library. Players can view events and submit flags, but cannot create or edit
CTFs. Each puzzle has a prompt, point value, optional downloadable file, and
private expected flag. The API checks submissions and records solved state per
user. Puzzle files are limited to 25 MB and stored under `App_Data/uploads`
relative to the API content root. CTF and challenge definitions are kept in
memory and reset when the API restarts, but submissions and awarded solve points
are stored in SQLite and appear on the leaderboard. Uploaded files remain on disk.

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

The backend account-management integration tests use xUnit and an isolated in-memory SQLite database:

```powershell
dotnet test backend\AuthApi.Tests\AuthApi.Tests.csproj
```

## Running end-to-end tests

For end-to-end (e2e) testing, run:

```bash
ng e2e
```

Angular CLI does not come with an end-to-end testing framework by default. You can choose one that suits your needs.

## Additional Resources

For more information on using the Angular CLI, including detailed command references, visit the [Angular CLI Overview and Command Reference](https://angular.dev/tools/cli) page.
