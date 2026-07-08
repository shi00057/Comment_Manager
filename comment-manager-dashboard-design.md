# Comment Manager Dashboard Architecture

## 1. Purpose

This document describes a practical and maintainable architecture for a **Comment Manager Dashboard** built with:

- ASP.NET Web Forms
- .NET Framework 4.8
- SQL Server
- Stored Procedures
- GridView
- JavaScript
- jQuery DataTables

The document is intended to serve as a reusable design reference for implementation, code review, and future AI-assisted discussions.

---

## 2. Business Scenario

The dashboard displays summary information about comments associated with audit reports.

A typical dashboard row represents one report or one report-comment thread and may contain:

- Report ID
- Report number
- Comment thread ID
- Current comment status
- Number of comments or replies
- Last reply date and time
- Name of the last person who replied
- Assigned reviewer
- Unread indicator
- A link to open the full comment details page

The dashboard does **not** load the full comment body.

The full comment history is loaded only after the user opens the details page.

Expected dashboard result size:

- Approximately 500 rows
- Mostly lightweight text, identifiers, dates, and status values

---

## 3. Recommended Design

For this data size and page purpose, the recommended solution is:

1. The user logs in.
2. The user opens the Comment Manager Dashboard.
3. The dashboard executes one SQL Server stored procedure.
4. The stored procedure returns all dashboard summary rows the current user is authorized to view.
5. The server binds the result to a GridView.
6. The GridView renders a normal HTML table.
7. JavaScript and DataTables provide:
   - Client-side pagination
   - Page-size selection
   - Sorting
   - Status filtering
   - Report ID filtering
   - Date-range filtering
   - Keyword search
   - Visible-result statistics
8. The user clicks an `Open` link to view the full comment thread.
9. The details page validates authorization again before loading the comment body.

This is a **server-loaded, client-filtered dashboard**.

---

## 4. Why This Design Is Appropriate

Loading approximately 500 lightweight rows into the browser is reasonable.

The browser can efficiently handle:

- 500 table rows
- Pagination with 30, 50, or 100 rows per page
- Sorting
- Multiple filters
- Search
- Result counting

Because the full comment body is not included, the initial HTML remains relatively small.

This design avoids unnecessary server requests every time the user changes a filter.

For example, the following actions should not require a database call:

- Change status from `All` to `Open`
- Search for a report number
- Change the page size from 30 to 50
- Sort by last reply date
- Filter the current result set by reviewer

SQL Server is still responsible for:

- Authorization filtering
- Returning only permitted records
- Producing the initial dashboard dataset
- Efficiently calculating summary information

JavaScript is responsible only for interacting with data that the server has already approved and returned.

---

## 5. Important Architectural Boundary

Client-side filtering is a user-interface feature.

It is **not** a security feature.

The server must never return unauthorized rows and depend on JavaScript to hide them.

A user can inspect:

- The HTML source
- Browser developer tools
- Network responses
- JavaScript variables
- Hidden table rows

Therefore, authorization filtering must happen before data is returned from SQL Server.

---

## 6. High-Level Data Flow

```text
User Login
    |
    v
Comment Dashboard Page
    |
    v
Page_Load: !IsPostBack
    |
    v
Execute Dashboard Stored Procedure
    |
    v
Return Authorized Summary Rows
    |
    v
Bind DataTable to GridView
    |
    v
Render HTML Table
    |
    v
Initialize DataTables
    |
    +--> Client-Side Pagination
    +--> Client-Side Sorting
    +--> Client-Side Filtering
    +--> Client-Side Result Counts
    |
    v
User Clicks Open
    |
    v
Comment Details Page
    |
    v
Validate Authorization Again
    |
    v
Load Full Comment Thread
```

---

## 7. Separation of Responsibilities

### 7.1 Login Process

The login process should only authenticate the user and establish the user session.

It should not directly load the dashboard dataset.

Recommended login responsibility:

```text
Validate credentials
Create authentication/session state
Redirect to the dashboard or home page
```

### 7.2 Dashboard Page

The dashboard page should load the dashboard data when the page is opened.

Recommended dashboard responsibility:

```text
Read the current authenticated user ID
Execute the dashboard stored procedure
Bind the result to the GridView
Render the page
Initialize client-side table features
```

This separation improves maintainability and avoids coupling authentication code to a specific page.

---

## 8. Recommended Project Structure

A simple Web Forms structure could be:

```text
/CommentManager
    CommentDashboard.aspx
    CommentDashboard.aspx.cs
    CommentDetails.aspx
    CommentDetails.aspx.cs

/DataAccess
    CommentDashboardRepository.cs
    CommentRepository.cs
    SqlConnectionFactory.cs

/Models
    CommentDashboardRow.cs
    CommentThread.cs
    CommentReply.cs

/Scripts
    comment-dashboard.js
    jquery.js
    datatables.js

/Content
    datatables.css
    comment-dashboard.css
```

For an existing legacy application, a `DataTable` can be used instead of strongly typed model classes.

A repository layer is still recommended so the page code-behind does not contain large SQL access blocks.

---

## 9. Stored Procedure Responsibilities

The dashboard stored procedure should:

- Accept the current user ID or another trusted authorization identifier
- Return only reports the current user can access
- Return summary fields only
- Calculate the latest reply information efficiently
- Avoid returning full comment bodies
- Return stable identifiers required by the details page
- Use a predictable default sort order

Example result columns:

```text
ReportId
ReportNumber
CommentThreadId
StatusCode
StatusDisplayName
CommentCount
LastReplyDate
LastReplyByUserId
LastReplyByDisplayName
AssignedReviewerId
AssignedReviewerDisplayName
HasUnreadReply
```

---

## 10. Example Stored Procedure Shape

The exact table names will depend on the application.

```sql
CREATE PROCEDURE dbo.CommentDashboard_GetByUser
    @CurrentUserId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        r.ReportId,
        r.ReportNumber,
        ct.CommentThreadId,
        ct.StatusCode,
        s.StatusDisplayName,
        commentSummary.CommentCount,
        lastReply.LastReplyDate,
        lastReply.LastReplyByUserId,
        lastReplyUser.DisplayName AS LastReplyByDisplayName,
        ct.AssignedReviewerId,
        reviewer.DisplayName AS AssignedReviewerDisplayName,
        CASE
            WHEN ct.LastReadDate IS NULL THEN 1
            WHEN lastReply.LastReplyDate > ct.LastReadDate THEN 1
            ELSE 0
        END AS HasUnreadReply
    FROM dbo.Reports AS r
    INNER JOIN dbo.CommentThreads AS ct
        ON ct.ReportId = r.ReportId
    INNER JOIN dbo.CommentStatuses AS s
        ON s.StatusCode = ct.StatusCode

    OUTER APPLY
    (
        SELECT
            COUNT_BIG(*) AS CommentCount
        FROM dbo.CommentReplies AS cr
        WHERE cr.CommentThreadId = ct.CommentThreadId
          AND cr.IsDeleted = 0
    ) AS commentSummary

    OUTER APPLY
    (
        SELECT TOP (1)
            cr.ReplyDate AS LastReplyDate,
            cr.CreatedByUserId AS LastReplyByUserId
        FROM dbo.CommentReplies AS cr
        WHERE cr.CommentThreadId = ct.CommentThreadId
          AND cr.IsDeleted = 0
        ORDER BY
            cr.ReplyDate DESC,
            cr.CommentReplyId DESC
    ) AS lastReply

    LEFT JOIN dbo.Users AS lastReplyUser
        ON lastReplyUser.UserId = lastReply.LastReplyByUserId

    LEFT JOIN dbo.Users AS reviewer
        ON reviewer.UserId = ct.AssignedReviewerId

    WHERE
        r.IsDeleted = 0
        AND ct.IsDeleted = 0
        AND EXISTS
        (
            SELECT 1
            FROM dbo.ReportUserAccess AS accessRule
            WHERE accessRule.ReportId = r.ReportId
              AND accessRule.UserId = @CurrentUserId
              AND accessRule.CanViewComments = 1
        )

    ORDER BY
        lastReply.LastReplyDate DESC,
        r.ReportId DESC;
END;
GO
```

This is only a structural example.

The actual authorization logic may be based on:

- User ID
- Team
- Department
- Role
- Report assignment
- Reviewer assignment
- Application permission records

The important rule is that authorization must be enforced on the server.

---

## 11. Stored Procedure Performance Notes

Returning only 500 rows does not automatically guarantee that the query is efficient.

The underlying tables may contain:

- Thousands of reports
- Hundreds of thousands of replies
- Large audit history tables

The stored procedure should be reviewed using the SQL Server execution plan.

Potentially useful indexes may include:

```text
CommentReplies
    CommentThreadId
    ReplyDate DESC
    CommentReplyId DESC

ReportUserAccess
    UserId
    ReportId
    CanViewComments

CommentThreads
    ReportId
    StatusCode
    AssignedReviewerId
```

The exact index order and included columns must be based on actual query plans and table statistics.

Do not create indexes only from a generic example without validating them.

---

## 12. Dashboard Page Lifecycle

The dashboard should query the database when the page is first opened.

```csharp
protected void Page_Load(object sender, EventArgs e)
{
    if (!IsPostBack)
    {
        BindCommentDashboard();
    }
}
```

Recommended binding method:

```csharp
private void BindCommentDashboard()
{
    int currentUserId = GetCurrentUserId();

    DataTable dashboardData =
        CommentDashboardRepository.GetByUser(currentUserId);

    gvComments.DataSource = dashboardData;
    gvComments.DataBind();

    lblLastRefreshed.Text =
        DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
}
```

The current user ID must come from trusted server-side state, such as:

- Authenticated identity
- Session
- Claims
- Forms Authentication context
- Application security context

Do not accept the current user ID directly from a query string or hidden field.

---

## 13. Repository Example

```csharp
using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;

public static class CommentDashboardRepository
{
    public static DataTable GetByUser(int currentUserId)
    {
        string connectionString =
            ConfigurationManager
                .ConnectionStrings["ApplicationDatabase"]
                .ConnectionString;

        DataTable result = new DataTable();

        using (SqlConnection connection =
            new SqlConnection(connectionString))
        using (SqlCommand command =
            new SqlCommand(
                "dbo.CommentDashboard_GetByUser",
                connection))
        using (SqlDataAdapter adapter =
            new SqlDataAdapter(command))
        {
            command.CommandType =
                CommandType.StoredProcedure;

            command.Parameters.Add(
                "@CurrentUserId",
                SqlDbType.Int).Value = currentUserId;

            connection.Open();
            adapter.Fill(result);
        }

        return result;
    }
}
```

This keeps database access outside the page code-behind.

---

## 14. Recommended GridView Configuration

The GridView should render all rows to the browser.

Do not enable GridView server-side paging when JavaScript is responsible for paging.

```aspx
<asp:GridView
    ID="gvComments"
    runat="server"
    AutoGenerateColumns="False"
    ClientIDMode="Static"
    EnableViewState="false"
    AllowPaging="false"
    UseAccessibleHeader="true"
    CssClass="display comment-grid"
    OnPreRender="gvComments_PreRender">

    <Columns>
        <asp:BoundField
            DataField="ReportNumber"
            HeaderText="Report" />

        <asp:BoundField
            DataField="StatusDisplayName"
            HeaderText="Status" />

        <asp:BoundField
            DataField="CommentCount"
            HeaderText="Comments" />

        <asp:TemplateField HeaderText="Last Reply">
            <ItemTemplate>
                <span
                    data-order='<%# Eval(
                        "LastReplyDate",
                        "{0:yyyy-MM-dd HH:mm:ss}") %>'>
                    <%#: Eval(
                        "LastReplyDate",
                        "{0:MMM d, yyyy h:mm tt}") %>
                </span>
            </ItemTemplate>
        </asp:TemplateField>

        <asp:BoundField
            DataField="LastReplyByDisplayName"
            HeaderText="Last Reply By" />

        <asp:BoundField
            DataField="AssignedReviewerDisplayName"
            HeaderText="Assigned To" />

        <asp:TemplateField HeaderText="Unread">
            <ItemTemplate>
                <%# Convert.ToBoolean(
                    Eval("HasUnreadReply"))
                    ? "Yes"
                    : "No" %>
            </ItemTemplate>
        </asp:TemplateField>

        <asp:TemplateField HeaderText="Action">
            <ItemTemplate>
                <a href='<%# GetCommentDetailsUrl(
                    Eval("ReportId"),
                    Eval("CommentThreadId")) %>'>
                    Open
                </a>
            </ItemTemplate>
        </asp:TemplateField>
    </Columns>
</asp:GridView>
```

---

## 15. Why ViewState Should Be Disabled

For this dashboard, the GridView is used mainly as an HTML table renderer.

The browser handles:

- Paging
- Filtering
- Sorting
- Search

The server does not need to preserve all GridView row state between postbacks.

Therefore:

```aspx
EnableViewState="false"
```

is recommended.

Benefits:

- Smaller HTML response
- Smaller hidden `__VIEWSTATE` field
- Faster page transfer
- Less serialization work

Important limitation:

If the page performs a server-side postback, the GridView must be rebound if its contents are needed after the postback.

For this reason, dashboard filter controls should preferably be normal HTML controls and JavaScript controls rather than ASP.NET server buttons.

---

## 16. Render a Proper HTML Table Header

DataTables works best when the GridView produces a standard `<thead>`.

```csharp
protected void gvComments_PreRender(
    object sender,
    EventArgs e)
{
    if (gvComments.HeaderRow != null)
    {
        gvComments.HeaderRow.TableSection =
            TableRowSection.TableHeader;
    }
}
```

The browser should receive markup similar to:

```html
<table id="gvComments">
    <thead>
        <tr>
            <th>Report</th>
            <th>Status</th>
            <th>Comments</th>
            <th>Last Reply</th>
            <th>Last Reply By</th>
            <th>Assigned To</th>
            <th>Unread</th>
            <th>Action</th>
        </tr>
    </thead>
    <tbody>
        ...
    </tbody>
</table>
```

---

## 17. DataTables Configuration

Recommended initial configuration:

```javascript
$(function () {
    const table = $('#gvComments').DataTable({
        pageLength: 30,

        lengthMenu: [
            [30, 50, 100, -1],
            [30, 50, 100, 'All']
        ],

        order: [[3, 'desc']],

        stateSave: true,

        autoWidth: false
    });

    initializeDashboardFilters(table);
    updateResultCount(table);

    table.on('draw', function () {
        updateResultCount(table);
    });
});
```

Recommended behaviors:

- Default page size: 30
- Available sizes: 30, 50, 100, All
- Default sorting: Last Reply descending
- Save table state between visits
- Recalculate result counts after filtering or paging

---

## 18. Filter Controls

Example filter area:

```html
<div class="dashboard-filters">
    <label for="filterReport">
        Report
    </label>
    <input
        type="text"
        id="filterReport"
        autocomplete="off" />

    <label for="filterStatus">
        Status
    </label>
    <select id="filterStatus">
        <option value="">All Statuses</option>
        <option value="Open">Open</option>
        <option value="In Progress">In Progress</option>
        <option value="Waiting">Waiting</option>
        <option value="Resolved">Resolved</option>
        <option value="Closed">Closed</option>
    </select>

    <label for="filterFromDate">
        Last Reply From
    </label>
    <input
        type="date"
        id="filterFromDate" />

    <label for="filterToDate">
        Last Reply To
    </label>
    <input
        type="date"
        id="filterToDate" />

    <button
        type="button"
        id="clearFilters">
        Clear Filters
    </button>
</div>

<div id="resultCount"></div>
```

---

## 19. Column Filtering

```javascript
function initializeDashboardFilters(table) {
    $('#filterReport').on('input', function () {
        table
            .column(0)
            .search(this.value)
            .draw();
    });

    $('#filterStatus').on('change', function () {
        const value =
            $.fn.dataTable.util.escapeRegex(this.value);

        table
            .column(1)
            .search(
                value ? '^' + value + '$' : '',
                true,
                false)
            .draw();
    });

    $('#clearFilters').on('click', function () {
        $('#filterReport').val('');
        $('#filterStatus').val('');
        $('#filterFromDate').val('');
        $('#filterToDate').val('');

        table.search('');
        table.columns().search('');
        table.draw();
    });
}
```

The exact column indexes must match the final GridView column order.

If the table structure changes, update the JavaScript accordingly.

---

## 20. Date-Range Filtering

DataTables supports custom search functions.

```javascript
$.fn.dataTable.ext.search.push(
    function (settings, rowData, rowIndex) {
        if (settings.nTable.id !== 'gvComments') {
            return true;
        }

        const fromValue =
            document.getElementById(
                'filterFromDate').value;

        const toValue =
            document.getElementById(
                'filterToDate').value;

        const row =
            settings.aoData[rowIndex].nTr;

        const lastReplyElement =
            row.querySelector(
                'td:nth-child(4) [data-order]');

        if (!lastReplyElement) {
            return true;
        }

        const dateTimeValue =
            lastReplyElement.getAttribute(
                'data-order');

        const rowDate =
            dateTimeValue.substring(0, 10);

        const matchesFrom =
            !fromValue || rowDate >= fromValue;

        const matchesTo =
            !toValue || rowDate <= toValue;

        return matchesFrom && matchesTo;
    });
```

Trigger redraw when the dates change:

```javascript
$('#filterFromDate, #filterToDate')
    .on('change', function () {
        $('#gvComments')
            .DataTable()
            .draw();
    });
```

Using `yyyy-MM-dd` values avoids ambiguous regional date parsing.

---

## 21. Result Count

```javascript
function updateResultCount(table) {
    const filteredCount =
        table
            .rows({ search: 'applied' })
            .count();

    const totalCount =
        table
            .rows()
            .count();

    $('#resultCount').text(
        'Showing ' +
        filteredCount +
        ' of ' +
        totalCount +
        ' records');
}
```

This gives the user immediate feedback after applying filters.

---

## 22. Dashboard Summary Cards

Because the entire approved result set is already in the browser, summary cards can be calculated client-side.

Examples:

```text
Total
Open
Waiting
Resolved
Closed
Unread
```

These values can represent either:

- All loaded rows
- The currently filtered rows

The interface should clearly label which meaning is being used.

For example:

```text
Filtered Results
Open: 12
Waiting: 4
Resolved: 31
```

---

## 23. URL Generation

The stored procedure should return IDs, not a fully constructed application URL.

Recommended database output:

```text
ReportId
CommentThreadId
```

Recommended server-side URL generation:

```csharp
protected string GetCommentDetailsUrl(
    object reportId,
    object commentThreadId)
{
    string reportValue =
        Convert.ToString(reportId);

    string threadValue =
        Convert.ToString(commentThreadId);

    return ResolveUrl(
        "~/CommentManager/CommentDetails.aspx" +
        "?reportId=" +
        Server.UrlEncode(reportValue) +
        "&threadId=" +
        Server.UrlEncode(threadValue));
}
```

Reasons:

- The database remains independent from application routes
- URL encoding is handled by the application
- Page paths can change without modifying SQL
- Routing rules remain in the web layer

---

## 24. Details Page Authorization

The details page must never assume that a query string is trustworthy.

A user can manually change:

```text
CommentDetails.aspx?reportId=1001&threadId=25
```

to another ID.

The server must verify that:

- The user is authenticated
- The report exists
- The thread exists
- The thread belongs to the report
- The current user can access the report
- The current user can view the comment thread

Example structure:

```csharp
protected void Page_Load(object sender, EventArgs e)
{
    if (!IsPostBack)
    {
        LoadCommentThread();
    }
}

private void LoadCommentThread()
{
    int currentUserId =
        GetCurrentUserId();

    int reportId =
        ParseRequiredInt(
            Request.QueryString["reportId"]);

    int threadId =
        ParseRequiredInt(
            Request.QueryString["threadId"]);

    bool canAccess =
        CommentRepository.UserCanAccessThread(
            currentUserId,
            reportId,
            threadId);

    if (!canAccess)
    {
        Response.StatusCode = 403;
        Response.End();
        return;
    }

    DataSet threadData =
        CommentRepository.GetThreadDetails(
            currentUserId,
            reportId,
            threadId);

    BindThread(threadData);
}
```

The repository or stored procedure should enforce the same authorization rule again.

---

## 25. Protect Against Cross-Site Scripting

Comments are user-generated content.

All comment text must be HTML encoded unless the application has a carefully designed and sanitized rich-text feature.

In Web Forms, prefer encoded binding:

```aspx
<%#: Eval("CommentText") %>
```

Avoid unencoded output such as:

```aspx
<%# Eval("CommentText") %>
```

when the value may contain user input.

Stored cross-site scripting is especially dangerous because malicious content can be saved in the database and later executed in another user's browser.

---

## 26. Refresh Strategy

The dashboard data is a snapshot from the time the page was loaded.

If another user updates a comment after the dashboard is opened, the current page will not automatically know.

The recommended first version should include:

- A `Refresh` button
- A `Last refreshed` timestamp

Example:

```html
<button
    type="button"
    id="refreshDashboard">
    Refresh
</button>
```

```javascript
document
    .getElementById('refreshDashboard')
    .addEventListener(
        'click',
        function () {
            window.location.reload();
        });
```

This is simple, predictable, and reliable.

A later version may add:

- Periodic version checks
- A notification that newer data is available
- Partial AJAX reload
- SignalR or another real-time mechanism

Automatic refresh should not unexpectedly interrupt a user's current filter, page, or reading position.

---

## 27. Do Not Store the DataTable in ViewState

Avoid:

```csharp
ViewState["DashboardData"] = dashboardData;
```

Reasons:

- ViewState is sent to the browser
- The page becomes larger
- Serialization and deserialization add overhead
- The same data is already rendered into the HTML table

---

## 28. Avoid Storing the Full Dataset in Session

Avoid keeping the entire dashboard result in Session unless there is a proven requirement.

```csharp
Session["DashboardData"] = dashboardData;
```

Potential problems:

- Memory consumption grows per user
- Data becomes stale
- Multiple web servers require shared session handling
- The browser already has the rendered data

Recommended flow:

```text
SQL Server
    |
    v
Temporary DataTable
    |
    v
GridView DataBind
    |
    v
HTML Response
    |
    v
Browser-Side Filtering
```

The temporary server-side `DataTable` can be released after rendering.

---

## 29. Avoid UpdatePanel for Dashboard Filtering

An ASP.NET UpdatePanel can make a postback look asynchronous, but it may still send:

- ViewState
- Control state
- Form data
- Partial HTML markup
- Web Forms lifecycle overhead

For a dashboard with 500 already-loaded rows, JavaScript filtering is simpler and more efficient.

If the application later requires server-side filtering, prefer a dedicated JSON endpoint such as:

- WebMethod
- PageMethod
- ASHX handler
- ASP.NET Web API 2 endpoint

---

## 30. Empty Results

If the stored procedure returns no rows, the page should show a clear message.

Example:

```text
No comment records are available for your current access level.
```

The page should not show an empty DataTables control with confusing pagination.

Possible GridView configuration:

```aspx
EmptyDataText="No comment records were found."
```

The JavaScript initialization should first confirm that the table contains a valid header.

---

## 31. Null Value Handling

Dashboard summary data may contain null values.

Examples:

- A comment thread has no reply yet
- No reviewer has been assigned
- Last reply user has been deactivated
- No last-read date exists

The stored procedure or UI should convert nulls into meaningful display values.

Examples:

```text
No replies
Unassigned
Unknown user
Never opened
```

Sorting values and display values may need to be different.

---

## 32. Client-Side State Saving

DataTables `stateSave: true` can preserve:

- Current page
- Page length
- Sorting
- Search terms

This improves usability when the user opens a details page and returns.

However, consider whether saved filters should persist after the user signs out or changes roles.

If security context changes, stored browser state must not be treated as authorization.

It only stores UI preferences.

---

## 33. Page Size Recommendation

Recommended choices:

```text
30
50
100
All
```

Default:

```text
30
```

`All` is acceptable for approximately 500 lightweight records.

If the result size grows substantially, remove `All` to prevent the browser from rendering a very large visible table.

---

## 34. Recommended First-Version Feature Set

### Required

- Load authorized dashboard rows when the dashboard opens
- GridView renders all summary records
- Client-side pagination
- Page-size dropdown
- Sort by last reply date
- Report search
- Status filter
- Date-range filter
- Result count
- Open-details link
- Details-page authorization
- Refresh button
- Last-refreshed timestamp
- HTML encoding
- ViewState disabled for the GridView

### Optional

- Assigned reviewer filter
- Last reply user filter
- Unread-only filter
- Summary cards
- Export of the currently filtered result
- Saved user filter preferences
- Highlighting overdue records

### Not Required for the First Version

- Server-side pagination
- AJAX paging
- UpdatePanel filtering
- Full comment body in the dashboard query
- Session storage of the dashboard dataset
- Automatic continuous refresh
- Real-time messaging
- URLs generated inside SQL Server

---

## 35. When to Upgrade to Server-Side Processing

The client-side design should be reconsidered if one or more of the following occurs:

- Results regularly exceed several thousand rows
- Initial page load becomes noticeably slow
- Generated HTML becomes too large
- Browser memory or rendering becomes a problem
- Users need to search the complete historical dataset
- Dashboard rows begin including large text fields
- Authorization rules become too expensive for a full initial query
- The dashboard must update nearly in real time
- The system requires very large exports

At that point, DataTables can be changed to server-side mode.

Example future architecture:

```text
Browser Filter Request
    |
    v
JSON Endpoint
    |
    v
Stored Procedure with:
    @Search
    @Status
    @FromDate
    @ToDate
    @PageNumber
    @PageSize
    @SortColumn
    @SortDirection
    |
    v
Return Only One Page of Rows
```

The current client-side solution does not prevent that future upgrade.

---

## 36. Final Decision Summary

| Area | Recommended Decision |
|---|---|
| Initial query | Run once when the dashboard page opens |
| Expected result | Approximately 500 lightweight summary rows |
| Full comment body | Load only on the details page |
| Pagination | Client-side |
| Default page size | 30 |
| Page-size options | 30, 50, 100, All |
| Filtering | Client-side JavaScript/DataTables |
| Sorting | Client-side |
| Authorization | Server-side and SQL-side |
| GridView paging | Disabled |
| GridView ViewState | Disabled |
| Data storage | Do not store the dashboard DataTable in Session or ViewState |
| Refresh | Manual Refresh button for the first version |
| URL creation | Application layer, not SQL Server |
| Details-page security | Revalidate access on every request |
| Future scalability | Upgrade to JSON and server-side paging only when needed |

---

## 37. Final Recommended Architecture

```text
ASP.NET Web Forms 4.8
        |
        +-- Dashboard page loads once
        |
        +-- Repository executes stored procedure
        |
        +-- SQL Server returns approximately 500
            authorized summary rows
        |
        +-- GridView renders a lightweight HTML table
        |
        +-- DataTables handles:
                - 30-row default page size
                - page-size dropdown
                - sorting
                - filtering
                - search
                - result counts
        |
        +-- Open link navigates to details page
        |
        +-- Details page revalidates authorization
        |
        +-- Full comment thread is queried only when needed
```

This solution is mature enough for the current application size, avoids unnecessary complexity, preserves security boundaries, and provides a clear path for future server-side scaling.
