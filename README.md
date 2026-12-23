# Campus Events and Workshops Management System

A server-rendered website where a university publishes events and workshops, students register for them, and organizers track attendance.

Built with ASP.NET Core Razor Pages on .NET 10, Entity Framework Core, ASP.NET Core Identity, SQL Server and Bootstrap.

## What it does

| Role | Can do |
|---|---|
| Visitor | Browse, search and filter published events, and open their details |
| Student | Register for events, cancel until the deadline, see current and past registrations, edit a profile |
| Organizer | Create, edit, publish, unpublish and cancel their own events, see participants, record attendance |
| Administrator | Manage every event, change roles, lock accounts, manage categories, view reports |

Anyone who creates an account becomes a Student. An administrator can change the role under **Users**. The person then has to log in again; open sessions end within a minute.

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- Visual Studio 2026 with the **ASP.NET and web development** workload, or any editor with the `dotnet` command line
- SQL Server: LocalDB (a Visual Studio component), Express, or Docker

## Database setup

Run the commands below in the folder that contains `CampusEvents.slnx`. The Package Manager Console in Visual Studio already starts there.

**1. Connection string.** `DefaultConnection` in `CampusEvents/appsettings.json` must name your SQL Server. In that file, write each backslash twice:

| SQL Server | Server name in the file |
|---|---|
| LocalDB | `(localdb)\\MSSQLLocalDB` |
| Express | `localhost\\SQLEXPRESS` |

For a server that needs a login, keep the password out of the source code:

```
dotnet user-secrets set 'ConnectionStrings:DefaultConnection' 'Server=localhost,1433;Database=CampusEvents;User Id=sa;Password=<your password>;TrustServerCertificate=True' --project CampusEvents
```

**2. Password for the seeded accounts.** Choose at least 8 characters with an uppercase letter, a lowercase letter, a digit and a symbol:

```
dotnet user-secrets set 'Seed:Password' '<your password>' --project CampusEvents
```

In the Windows Command Prompt, use double quotes instead of single quotes.

**3. Create the database.** There is no separate step. In Development, the app applies the migrations and adds the sample data when it starts.

To start again with fresh sample data, run `Drop-Database` in the Package Manager Console, then start the app.

## Run

In Visual Studio, open `CampusEvents.slnx`, make sure `CampusEvents` is the startup project, and press F5.

From the command line, in the folder that contains `CampusEvents.slnx`:

```
dotnet run --project CampusEvents --launch-profile https
```

Then open https://localhost:7154. The first time, run `dotnet dev-certs https --trust` if the browser warns about the certificate.

### Seeded accounts

All of them use the password from step 2 above.

| Role | Email |
|---|---|
| Administrator | `admin@campus.example` |
| Organizer | `organizer1@campus.example` to `organizer3@campus.example` |
| Student | `student1@campus.example` to `student12@campus.example` |

The sample data has 25 events: past, upcoming, full, one with a single seat left, cancelled and draft. **Database check** in the footer shows the applied migrations and the number of rows in each table. It works only in the Development environment.

## Tests

The tests need the same SQL Server as the website. They create a separate database called `CampusEvents_Tests` and delete it at the end, so the website's data is never touched.

In Visual Studio, open **Test > Test Explorer** and choose **Run All**. From the command line:

```
dotnet test
```

The most important test sends 20 students to an event with one seat at the same moment and checks that exactly one gets it.

## Database design

![ER diagram](docs/er-diagram.png)

SQL Server itself enforces the key rules, so a mistake in a page cannot break them:

- An event ends after it starts, and registration closes no later than the start.
- Capacity is positive, and the confirmed count stays between 0 and the capacity.
- A student has at most one registration row per event, and a registration has at most one attendance record.
- Category names are unique, and a category in use cannot be deleted.

## How the main requirements are met

| Requirement | Where |
|---|---|
| No overbooking when two students take the last seat | `RegistrationService.RegisterAsync` checks and claims a seat in one SQL statement, inside a transaction |
| No duplicate registrations | The unique index on `EventId` and `StudentId`, and `RegistrationService` |
| Registration refused when full, cancelled or past the deadline | `RegistrationService.RegisterAsync` |
| Only the owner or an administrator edits an event | `EventAccess.ManageableBy`, the first step of every query in `EventManagementService` |
| Attendance only for registered participants | `AttendanceService.SaveAsync` |
| Role-based access, also when an address is typed by hand | Folder policies in `Program.cs` |
| System-wide reports | `ReportService` and `Pages/Admin/Reports.cshtml` |
| Search, filters and pagination | `EventService.SearchAsync` |
| Server-side validation | `EventInput`, `CategoryInput`, and the `InputModel` classes in `Pages/Account` |
| Forms cannot change hidden fields such as the owner or status | Forms bind to input classes, never to entities |
| Errors shown without technical details | `Pages/Error.cshtml` and `Pages/Status.cshtml` |

## Decisions

- An event is a single session. To run a workshop twice, create two events.
- Students can cancel until the registration deadline.
- Registering again after cancelling reuses the same row.
- An event with registrations cannot be unpublished, only cancelled. Cancelling is final.
- Attendance can be recorded from the moment the event starts, and corrected later.
- Dates and times are campus local time (Africa/Cairo), whatever the server's time zone. See `CampusClock`.
- Accounts are locked instead of deleted, so events and attendance records stay complete.

## Folder structure

```
CampusEvents.slnx
README.md
docs/             ER diagram
CampusEvents/
  Data/           Database context, seed data
    Configurations/ Column lengths, constraints and relationships
    Migrations/   Database changes, in order
  Models/         Entities, form input, enums, role and policy names
  Pages/          Razor Pages
    Account/      Register, log in, profile, change password
    Admin/        Users, roles, categories and reports
    Dev/          Development-only database check
    Events/       Event catalogue and details
    Organizer/    Create, edit, publish and cancel events, record attendance
    Shared/       Layout and partial views
    Student/      Current and past registrations
  Services/       Business rules and queries, campus clock, date and seat texts
  wwwroot/        CSS, JavaScript, Bootstrap
  Program.cs      Services, access rules and request pipeline
CampusEvents.Tests/  Registration, attendance, administration and report tests
```
