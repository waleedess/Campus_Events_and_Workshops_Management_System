# Campus Events and Workshops Management System

A server-rendered website where a university publishes events and workshops, students register for them, and organizers track attendance.

Built with ASP.NET Core Razor Pages, Entity Framework Core and SQL Server.

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- Visual Studio 2026 with the **ASP.NET and web development** workload, or any editor with the `dotnet` command line
- SQL Server: LocalDB (a Visual Studio component), Express, or Docker

## Database setup

Run the commands below in the folder that contains `CampusEvents.slnx`. The Package Manager Console in Visual Studio already starts there.

**1. Connection string.** `DefaultConnection` in `CampusEvents/appsettings.json` must name your SQL Server. For a server that needs a login, keep the password out of the source code:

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

### Seeded accounts

All of them use the password from step 2.

| Role | Email |
|---|---|
| Administrator | `admin@campus.example` |
| Organizer | `organizer1@campus.example` to `organizer3@campus.example` |
| Student | `student1@campus.example` to `student12@campus.example` |

Anyone who creates an account becomes a Student. An administrator can change the role under **Users**. The person then has to log in again; open sessions end within a minute.

| Folder | Who can open it |
|---|---|
| `/Student` | Students |
| `/Organizer` | Organizers and administrators |
| `/Admin` | Administrators |

## Run

In Visual Studio, open `CampusEvents.slnx` and press F5.

From the command line, in the folder that contains `CampusEvents.slnx`:

```
dotnet run --project CampusEvents --launch-profile https
```

Then open https://localhost:7154. The first time, run `dotnet dev-certs https --trust` if the browser warns about the certificate.

To see the applied migrations and the number of rows in each table, open **Database check** in the footer. The link and page work only in the Development environment.

## Tests

The tests need the same SQL Server as the website. They create a separate database called `CampusEvents_Tests` and delete it at the end, so the website's data is never touched.

In Visual Studio, open **Test > Test Explorer** and choose **Run All**. From the command line:

```
dotnet test
```

The most important test sends 20 students to an event with one seat at the same moment and checks that exactly one gets it.

## Folder structure

```
CampusEvents.slnx
README.md
CampusEvents/
  Data/           Database context, seed data
    Configurations/ Column lengths, constraints and relationships
    Migrations/   Database changes, in order
  Models/         Entities, form input, enums, role and policy names
  Pages/          Razor Pages
    Account/      Register, log in, profile, change password
    Admin/        Users, roles and categories
    Dev/          Development-only database check
    Events/       Event catalogue and details
    Organizer/    Create, edit, publish and cancel events, record attendance
    Shared/       Layout and partial views
    Student/      Current and past registrations
  Services/       Event queries and changes, registration, attendance, administration, access rules, campus clock, date and seat texts
  wwwroot/        CSS, JavaScript, Bootstrap
  Program.cs      Services and request pipeline
CampusEvents.Tests/  Registration, attendance and administration tests
```
