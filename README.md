# ClinicFlow

ClinicFlow is a fictional clinic billing workflow built with ASP.NET Core Razor Pages, ASP.NET Core Identity, Entity Framework Core, and SQL Server. It demonstrates staff sign-in, service catalog management, invoice and payment tracking, and controlled CSV import workflows.

> **Demo only:** All clinic, client, encounter, and billing data in this project is fictional. Do not enter patient health information, real payment data, or other sensitive information.

## Features

- Staff-only dashboard, invoice, service catalog, and EMR import pages.
- Invoice creation with automatically generated invoice numbers.
- Fictional payment ledger and outstanding balance calculations. No payment is collected.
- Invoice search by invoice number or client reference, with status filters.
- CSV export that follows the active invoice search and status filters.
- EMR encounter CSV preview, service validation, duplicate-import protection, and transactional invoice creation.
- Import batch history with links to the created invoices.
- Service catalog endpoints at `/api/services` and `/api/services/{code}`.
- Development OpenAPI document at `/openapi/v1.json`.

## Architecture

```mermaid
flowchart LR
    Staff["Clinic staff"] --> Web["ASP.NET Core Razor Pages and Identity"]
    Csv["Fictional EMR CSV"] --> Web
    Web --> Api["Service API and Development OpenAPI"]
    Web --> Ef["Entity Framework Core"]
    Ef --> Sql["SQL Server"]
```

The GitHub Actions [build workflow](https://github.com/roshan-shibu/ClinicFlow/actions/workflows/build.yml) restores and compiles the project for pushes and pull requests.

## Requirements

- .NET 10 SDK.
- SQL Server Express using the instance name `SQLEXPRESS04`, or another SQL Server instance configured in `appsettings.Development.json`.

The development connection string targets a local SQL Server Express database named `ClinicFlowDevDb` and uses Windows trusted authentication.

## Run locally

Run these commands from the project directory.

1. Restore packages and the local Entity Framework tool:

   ```powershell
   dotnet restore
   dotnet tool restore
   ```

2. Set a local development password for the seeded staff account. Choose your own strong password; keep it out of source control.

   ```powershell
   dotnet user-secrets set "DemoStaff:Password" "Replace-With-Your-Local-Password-123!"
   ```

3. Create or update the local database:

   ```powershell
   dotnet ef database update
   ```

4. Start the app:

   ```powershell
   dotnet run
   ```

The HTTP development profile runs at <http://localhost:5033>. On first development startup, ClinicFlow creates the fictional staff account and assigns it the `Staff` role.

**Demo sign-in:** `staff@clinicflow.example` with the password you set above.

To run the published package locally, publish it and launch the included Windows helper:

```powershell
dotnet publish ClinicFlow.csproj --configuration Release --output .\publish
.\run-local.cmd
```

The helper starts the package at <http://localhost:5055> using the Development environment and the local SQL Server connection string.

## Try the EMR import

1. Sign in and open **EMR imports**.
2. Select `Samples/Emr/demo-encounters.csv` and choose **Preview import**.
3. Review the fictional encounter rows and calculated total, then confirm the import.
4. Open **Import history** to view the batch and its invoice links.

The CSV must have these columns: `EncounterReference,ClientReference,ServiceDate,ServiceCode,Quantity`. The included sample uses fictional client and encounter references and active services in the demo catalog.

## Service API

With the app running, use these development endpoints:

```text
GET http://localhost:5033/api/services
GET http://localhost:5033/api/services/CONSULT-001
GET http://localhost:5033/openapi/v1.json
```

Unknown or inactive service codes return `404`. The OpenAPI document is mapped in the Development environment.

## Automated tests

Run the test project from the repository root:

```powershell
dotnet test .\Tests\ClinicFlow.Tests\ClinicFlow.Tests.csproj --configuration Release
```

The current tests cover valid and quoted CSV fields, service-code normalization, duplicate encounter references, invalid dates and quantities, and empty imports. GitHub Actions runs this test command for pushes and pull requests.

## Project structure

```text
Data/          EF Core context and development staff seeder
Imports/       EMR CSV parsing and validation
Migrations/    EF Core database migrations
Models/        Invoices, payments, services, and import records
Pages/         Razor Pages for dashboard, invoices, services, and imports
Samples/Emr/   Fictional CSV examples
```

## Safety and scope

This repository is a local portfolio/demo application. The payment feature records fictional ledger entries only; it does not connect to a payment processor. The development staff seeder runs only in the Development environment. Do not use this project for real clinic operations or real patient and payment data.
