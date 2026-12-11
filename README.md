# ChatRoom Legacy Code Exam

Solution to the SoftUni Software Engineering exam on maintaining legacy code.
The supplied ChatRoom ASP.NET Core application has been upgraded to .NET 10 LTS,
refactored onto a service layer with asynchronous database access, covered by
automated tests, and completed with room-membership management.

Exam instructions: [docs/05.Working-with-Legacy-Code-Exam.docx](docs/05.Working-with-Legacy-Code-Exam.docx)

## Student

- **Name:** Hristo Panayotov
- **Class:** 12V

## Requirements

- **.NET 10 SDK** (built and tested with SDK `10.0.401`; any 10.0.x SDK works).
  All five projects target `net10.0`.
- An IDE that supports .NET 10 (Visual Studio 2026, Rider, VS Code + C# Dev Kit)
  or just the .NET CLI.
- **SQL Server** for the web application only. The default connection string uses
  SQL Server Express **LocalDB** on Windows. The tests do not need SQL Server.

## Local database setup

The connection string is in `ChatRoom.WebApp/appsettings.json`:

```text
Server=(localdb)\mssqllocaldb;Database=ChatRoom;Trusted_Connection=True;MultipleActiveResultSets=true
```

1. Make sure LocalDB is installed (it comes with Visual Studio, or install
   *SQL Server Express LocalDB*). `sqllocaldb info` should list `MSSQLLocalDB`.
2. There is nothing else to do: on first start the application calls
   `EnsureCreated()`, which creates the `ChatRoom` database and seeds the demo data.

To use another SQL Server instance (or Linux/macOS with SQL Server in Docker),
override the connection string without committing credentials, for example with
user secrets:

```text
dotnet user-secrets --project ChatRoom.WebApp set "ConnectionStrings:DefaultConnection" "Server=localhost,1433;Database=ChatRoom;User Id=sa;Password=<your password>;TrustServerCertificate=True"
```

or an environment variable `ConnectionStrings__DefaultConnection`.

`EnsureCreated()` does not change an existing database. To start again from the
seed data, drop the `ChatRoom` database (in SSMS, Visual Studio's SQL Server Object
Explorer, or with `sqlcmd -S "(localdb)\mssqllocaldb" -Q "DROP DATABASE ChatRoom"`)
and start the app again.

## Build, test and run

From the solution directory:

```text
dotnet restore ChatRoom.sln
dotnet build ChatRoom.sln
dotnet test ChatRoom.sln
dotnet run --project ChatRoom.WebApp
```

Open the URL printed by the application. The launch profile uses
`https://localhost:13369` and `http://localhost:13370`. If the browser complains
about the HTTPS certificate, run `dotnet dev-certs https --trust` once.

Demonstration accounts (password = username):

| Username | Password |
| --- | --- |
| guest | guest |
| guest2 | guest2 |
| maria | maria |

## Changes

### Framework upgrade (.NET 6 → .NET 10 LTS)

- All five projects (`ChatRoom.Data`, `ChatRoom.Services`, `ChatRoom.WebApp`,
  `ChatRoom.Tests.Common`, `ChatRoom.Tests`) now target `net10.0`.
- Entity Framework Core, SQL Server, InMemory and ASP.NET Core Identity packages are
  aligned on **10.0.16** (before: a mix of 6.0.11 and InMemory 7.0.0):
  `Microsoft.EntityFrameworkCore`, `.SqlServer`, `.InMemory`, `.Tools`,
  `Microsoft.AspNetCore.Identity.EntityFrameworkCore`, `Microsoft.AspNetCore.Identity.UI`,
  `Microsoft.AspNetCore.Diagnostics.EntityFrameworkCore`.
- Removed obsolete or unused packages:
  - `Microsoft.AspNetCore.Identity` 2.2.0 (an ASP.NET Core 2.x package; its types now
    come from the shared framework through `Identity.EntityFrameworkCore`).
  - `Microsoft.AspNetCore.Mvc.Razor.RuntimeCompilation` (never enabled in `Program.cs`
    and obsolete in .NET 10; Razor hot reload replaces it).
  - `Microsoft.VisualStudio.Web.CodeGeneration.Design` (Visual Studio scaffolding only,
    not used at runtime, and it pulled in `NuGet.Packaging`/`NuGet.Protocol` versions
    with a known vulnerability). Removed with it an unused
    `Microsoft.AspNetCore.Razor.Language.Intermediate` import in `Register.cshtml.cs`.
- Test packages updated: `Microsoft.NET.Test.Sdk` 18.13.0, `NUnit` 4.6.1,
  `NUnit3TestAdapter` 6.4.0, `NUnit.Analyzers` 4.15.0, `coverlet.collector` 10.1.1,
  `Moq` 4.20.72. `dotnet list package --vulnerable --include-transitive` reports no
  vulnerable packages.

### Service layer

- Controllers no longer use `ApplicationDbContext`; they depend on
  `IChatService`, `IHomeService`, `IMessageService` and `IUserService`, which are
  registered as scoped services in `Program.cs`. Controllers keep request handling,
  model validation, authorization checks and HTTP responses.
- View/form models moved from `ChatRoom.WebApp/Models` to
  `ChatRoom.Services/Models` (`ChatRoom.Services.Models.ChatRoom`, `.Home`,
  `.Message`), so services and views share them. New models: `UserModel`
  (id + username, so views no longer receive Identity entities) and
  `MembershipResult` (outcome of add/remove member requests).
- Project references: `WebApp → Services → Data`, `Tests → Services, Tests.Common, WebApp`.

### Asynchronous database access

All reads and writes use EF Core async APIs (`ToListAsync`, `FirstOrDefaultAsync`,
`AnyAsync`, `FindAsync`, `SaveChangesAsync`, …), and the async calls are awaited
through the service contracts and controller actions. No `Task.Run`, `.Result` or
`.Wait()` in application code.

### Room membership management

- **Add User** lists users who are not yet members of the room; clicking one adds them.
- **Remove User** (new view `Views/ChatRoom/RemoveUser.cshtml`) lists the room's
  members except the owner; clicking one removes them.
- Only the room owner can open these pages or post to them. The service checks the
  owner again on every POST and also that the room and user exist, refuses duplicate
  memberships, refuses removing a non-member, and refuses removing the owner (who
  would otherwise lose access to their own room). Invalid requests change nothing and
  return 404 (missing room/user) or 401 (not the owner); a duplicate add, removing a
  non-member or removing the owner shows an explanation on the Add/Remove page.
- After a successful change the user is redirected to the room page, which shows the
  updated member list.

### Other behaviour fixes

- Deleting a room explicitly removes its memberships and messages as well.
- Posting a message now checks that the room exists and that the user is a member
  (before, any logged-in user could post to any room id).
- Room messages are shown in the order they were posted; members are sorted by name.
- All MVC POST actions validate the anti-forgery token (global
  `AutoValidateAntiforgeryTokenAttribute`); the forms already render it.
- Skeleton bugs fixed: malformed `<p>` markup on the room page, a script error on rooms
  without messages, the navbar Logout form submitting as GET (two clicks to log out),
  a script error in `addClass.js` when the mobile menu button is used, and a wrong
  path to the unobtrusive-validation script on the Login/Register pages (404 with the
  .NET 10 Identity UI, so client-side validation did not run).
- Nullable-reference warnings in `ChatRoom.Data/ChatRoom.cs` and `TestDb.cs` resolved;
  the solution builds with no warnings.

### Tests

`ChatRoom.Tests` (NUnit, EF Core InMemory via `TestDb`, no SQL Server needed) has
20 tests covering room details, creation, deletion and editing, a user's rooms,
message creation, users available to add/remove, successful add and remove,
duplicate adds, invalid room or user, removing a non-member or the owner, and
non-owners trying to manage another user's room. Every test asserts on returned
data and/or on what was persisted (checked through a fresh `DbContext`).

## Source

Original teaching material: SoftUni / Software University, Software Engineering
course, Working with Legacy Code exam skeleton. The original ChatRoom project
is at <https://github.com/SoftUni/ChatRoom>. Existing third-party license files
are retained in `ChatRoom.WebApp/wwwroot/lib`.
