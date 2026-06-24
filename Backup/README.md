# CommentManager

CommentManager is a demo report review comment management system for ASP.NET Web Forms, C#, JavaScript, SQL Server, ADO.NET, repository classes, and stored procedures.

This first scaffold contains the database foundation only. Web Forms pages are intentionally not included yet.

## Roles

- Employee / Submitter: submits reports, reads reviewer comments, and replies to comments.
- Reviewer: reviews assigned reports, creates reviewer comments, reads employee replies, sends reminders, and closes report reviews.
- Admin: reserved for later.

## Workflow

1. An employee submits a report.
2. A reviewer is assigned to the report.
3. The reviewer adds reviewer comments for the report.
4. The employee reads unread reviewer comments.
5. The employee replies to reviewer comments.
6. The reviewer reads unread employee replies.
7. If a reviewer comment has no reply after 5 days, the reviewer can send a reminder.
8. Sending a reminder updates reminder fields on the reviewer comment and inserts a reminder log row.
9. The reviewer can close the report review.
10. Closed reports do not allow new reviewer comments, employee replies, or reminders.

## Database Scripts

Run the scripts in this order:

1. `Database/001_CreateTables.sql`
2. `Database/002_SeedData.sql`
3. `Database/003_StoredProcedures.sql`

## Data Model

The core tables are:

- `Users`: demo users and roles.
- `Reports`: submitted reports and review status.
- `ReviewerAssignments`: reviewer ownership for reports.
- `ReviewerComments`: comments created by reviewers, including unread tracking for employees, reply status, and reminder metadata.
- `EmployeeReplies`: replies created by employees, including unread tracking for reviewers.
- `ReminderLog`: immutable history of reminders sent by reviewers.

Reviewer comments and employee replies are stored in separate tables as required.

## Repository Direction

The Web Forms implementation can use repository classes backed by ADO.NET and these stored procedures. A practical next layer would include:

- `ReportRepository`
- `ReviewerCommentRepository`
- `EmployeeReplyRepository`
- `DashboardRepository`

Each repository should call stored procedures with parameterized `SqlCommand` objects.

## Web Forms App Setup

This repository includes a .NET Framework 4.8 ASP.NET Web Forms demo scaffold. Because the Web Forms CLI template is not available through the local `dotnet` CLI, open the project in Visual Studio on Windows with the ASP.NET and web development workload installed.

Recommended setup:

1. Open `CommentManager.sln` in Visual Studio.
2. Run the database scripts in order from the `Database` folder.
3. Update the `CommentManagerDb` connection string in `Web.config`:

   ```xml
   <add name="CommentManagerDb" connectionString="Server=YOUR_SQL_SERVER;Database=CommentManagerDemo;Trusted_Connection=True;TrustServerCertificate=True" providerName="System.Data.SqlClient" />
   ```

4. Start the site with IIS Express.
5. Open `Login.aspx` and choose one of the seeded demo users.

No real passwords are used. The demo login stores `Session["UserId"]`, `Session["RoleName"]`, and `Session["UserName"]`.

## Implemented Web Forms Pages

- `Login.aspx`: demo user selection backed by `App_Code/UserRepository.cs`.
- `Dashboard.aspx`: role-based notification cards backed by `App_Code/NotificationRepository.cs`.
- `Reports.aspx`: report list with employee pending-reply and reviewer overdue filters.
- `ReportDetails.aspx`: report metadata, reviewer comments, employee replies, reminders, and close-review actions.

All SQL calls in the app use parameterized `SqlCommand` objects. JavaScript is limited to confirm dialogs and character counters; role and permission checks are handled in C# code-behind.
