# Putnik | Bus Ticket Reservation System

A Serbian-language ASP.NET Core MVC web application for searching bus departures, selecting seats and managing ticket reservations. Developed as my final university project and defended in December 2026.

## Features

- **Passenger:** search by origin, destination and travel date, select available seats, reserve tickets, view ticket statuses and simulate payment.
- **Operator:** manage buses, routes, departures and tickets for a carrier.
- **Administrator:** manage users, carriers, cities, fares, system rules and reports.
- Seat availability is checked in the UI and service layer; a filtered unique database index on `TripId` and `SeatNumber` prevents concurrent active bookings for the same seat.
- A background service marks expired reservations and releases their seats.

## Technology and structure

C# · .NET 9 · ASP.NET Core MVC · EF Core · SQL Server · ASP.NET Core Identity · Razor · CSS

| Layer | Purpose |
| --- | --- |
| Views and ViewModels | Presentation and input |
| Controllers | Request handling and role-based access |
| Services | Reservation logic and expiration |
| Repositories and Data | Database access and constraints |

## Local demonstration

This repository is an academic demonstration, not a production booking or payment system. All seeded passenger accounts and documents are fictional; carrier names are illustrative. Never enter real payment or passenger information.

Prerequisites: .NET 9 SDK and SQL Server (LocalDB on Windows or another local SQL Server instance).

1. Clone the repository and open `AutobuskeKarte.sln`, or open a terminal at the repository root.
2. The default connection string targets a fresh Windows LocalDB database named `PutnikPortfolioDemo`. For another local SQL Server, set the `ConnectionStrings__DefaultConnection` environment variable with your local connection string. Do not commit credentials.
3. Supply a locally chosen demo password (at least 12 characters) before launching. This seeds demo accounts only in Development mode. In PowerShell:

   ```powershell
   $env:PUTNIK_DEMO_PASSWORD = Read-Host "Choose a local demo password"
   dotnet restore
   dotnet run
   ```

4. Open the localhost URL printed by the application. The database and synthetic sample data are initialized on first launch.
5. Sign in using `putnik@example.test`, `operator@example.test` or `admin@example.test` and the password you chose. Use a fresh database for this demonstration.

## Validation and future work

The original project was manually tested across 24 scenarios, including duplicate seat reservations and unauthorized role access. This portfolio copy excludes the original credentials and generated files. Future improvements include real payment integration, return trips, QR tickets and automated tests.

## Author

Igor Borisavljevic — final university project, 2026.
