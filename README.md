# FirebirdAdmin

FirebirdAdmin is a utility application designed to capture and archive historical performance and monitoring data from multiple Firebird databases. It queries Firebird's internal monitoring tables (`MON$`) and persists the results into a PostgreSQL database using Entity Framework Core.

## Purpose

The primary goal of this application is to build a historical record of database activity. By periodically snapshotting the `MON$` tables via configurable background tasks, administrators can:
- Analyze long-term performance trends across multiple servers.
- Debug historical locking or transaction issues.
- Monitor connection usage over time.
- Configure custom polling intervals for different databases.

## Technologies

- **Source Database(s):** Firebird SQL (via FirebirdClient)
- **Destination Database:** PostgreSQL (via Npgsql)
- **ORM:** Entity Framework Core
- **Framework:** .NET

## Project Structure

To maintain clarity and separation of concerns, the solution is organized into the following namespaces/directories:

- **FirebirdAdmin.Domain**: Contains the core data models representing Firebird monitoring snapshots (e.g., `MonAttachment`, `MonTransaction`).
- **FirebirdAdmin.Persistence**: Handles the Entity Framework Core context and migrations for the PostgreSQL destination database.
- **FirebirdAdmin.Services**: Encapsulates the logic for connecting to Firebird sources and the background worker services that execute polling tasks.
- **FirebirdAdmin**: The entry point application (Worker Service) responsible for configuration and dependency injection.

## Getting Started

### Prerequisites

1.  .NET SDK (version 6.0 or later recommended).
2.  Access to one or more Firebird databases.
3.  Access to a PostgreSQL database.

### Configuration

Update the `appsettings.json` (or equivalent configuration source) with your connection strings and Firebird database definitions:

```json
{
  "ConnectionStrings": {
    "PostgresConnection": "Host=localhost;Database=firebird_history;Username=postgres;Password=password"  }
}
```

### Database Migration

Ensure the PostgreSQL database schema is created. If using EF Core migrations:

```bash
dotnet ef database update
```

### Usage

Run the application to start the background services:

```bash
dotnet run
```