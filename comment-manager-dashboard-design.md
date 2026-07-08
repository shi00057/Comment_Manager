# Comment Manager Dashboard Design Proposal

## Technology Stack

- **Application:** ASP.NET Web Forms
- **Framework:** .NET Framework 4.8
- **Database:** SQL Server
- **Data access:** Stored procedure returning a `DataTable`
- **Server-side table control:** ASP.NET `GridView`
- **Client-side table behavior:** JavaScript with jQuery DataTables
- **Expected data volume:** Approximately 500 records per user
- **Primary use case:** Display and filter comments associated with audit reports

---

## 1. Purpose

The Comment Manager Dashboard allows an authenticated user to view comments associated with audit reports.

The dashboard must support:

- Viewing all comments that the current user is authorized to access
- Filtering by report ID
- Filtering by comment ID
- Filtering by status
- Filtering by date range
- Sorting by columns
- Client-side pagination
- Selecting the number of rows displayed per page
- Opening a comment or report through a generated URL
- Refreshing the data when the user needs the latest database state

The current estimate is approximately 500 rows per user. At this scale, loading the authorized result set once and performing filtering and pagination in the browser is a practical and mature solution.

---

## 2. Recommended Architecture

The recommended design is:

> Load the authorized dataset once when the user enters the dashboard, render all rows into the page, and use DataTables for client-side filtering, sorting, and pagination.

The execution flow is:

```text
User opens CommentDashboard.aspx
        |
        v
Server verifies the authenticated user
        |
        v
Server executes a stored procedure
        |
        v
Stored procedure returns only authorized comments
        |
        v
ASP.NET binds the result to a GridView
        |
        v
The browser initializes DataTables
        |
        v
Filtering, sorting, and pagination occur in the browser
```

This design avoids repeated database calls while the user changes filters.

---

## 3. Why This Design Is Appropriate

For approximately 500 rows, client-side processing provides several advantages:

- Fast filtering after the initial page load
- No full-page postback for each filter change
- No repeated stored procedure execution
- Immediate sorting and pagination
- Simpler implementation than server-side AJAX pagination
- Easy migration to server-side processing later if the dataset grows

The browser receives the entire authorized dataset once. DataTables then manages which rows are displayed.

This design should not be used as an authorization mechanism. Authorization must always be enforced before the data is returned to the browser.

---

## 4. Important Design Decision: Load on Dashboard Entry

The data should be loaded when the user enters the dashboard, not during the login process itself.

Recommended sequence:

```text
User logs in
    |
    v
User navigates to CommentDashboard.aspx
    |
    v
The dashboard loads its own data
```

This keeps responsibilities separated:

- The login process handles authentication.
- The dashboard handles comment data.
- Users who never open the dashboard do not cause an unnecessary database query.
- Refreshing the dashboard naturally reloads current data.

In Web Forms, the database query should normally run only on the first page load:

```csharp
protected void Page_Load(object sender, EventArgs e)
{
    if (!IsPostBack)
    {
        LoadCommentDashboard();
    }
}
```

---

## 5. Server-Side Responsibilities

The server remains responsible for:

- Authentication
- Authorization
- Executing the stored procedure
- Returning only permitted records
- Building trusted navigation URLs
- Encoding user-entered comment text
- Validating access again on the details page
- Returning the latest data when the dashboard is refreshed

JavaScript should be responsible only for presentation behavior.

---

## 6. Stored Procedure Design

The stored procedure should return only records that the current user is authorized to view.

Example:

```sql
CREATE PROCEDURE dbo.sp_GetCommentDashboard
    @CurrentUserId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        c.CommentId,
        c.ReportId,
        c.CreatedDate,
        c.CreatedBy,
        c.Status,
        c.CommentText
    FROM dbo.Comments AS c
    WHERE
        c.IsDeleted = 0
        AND EXISTS
        (
            SELECT 1
            FROM dbo.ReportReviewers AS rr
            WHERE rr.ReportId = c.ReportId
              AND rr.UserId = @CurrentUserId
        )
    ORDER BY
        c.CreatedDate DESC;
END
```

Using `EXISTS` is often safer than a direct join when the relationship table may contain multiple rows for the same report and user. It avoids accidentally returning duplicate comments.

The current user ID must be obtained from a trusted server-side identity source, such as:

- Forms Authentication
- Windows Authentication
- Session data created after authentication
- An application identity service

The application must not trust a user ID sent from JavaScript or a query string.

---

## 7. GridView Configuration

The GridView should render all returned rows because pagination will be handled by DataTables.

Recommended configuration:

```aspx
<asp:GridView
    ID="gvComments"
    runat="server"
    AutoGenerateColumns="False"
    AllowPaging="False"
    EnableViewState="False"
    ClientIDMode="Static"
    CssClass="display comment-grid"
    OnPreRender="gvComments_PreRender"
    OnRowDataBound="gvComments_RowDataBound">

    <Columns>

        <asp:BoundField
            DataField="ReportId"
            HeaderText="Report ID" />

        <asp:BoundField
            DataField="CommentId"
            HeaderText="Comment ID" />

        <asp:BoundField
            DataField="CreatedDate"
            HeaderText="Created Date"
            DataFormatString="{0:yyyy-MM-dd}" />

        <asp:BoundField
            DataField="CreatedBy"
            HeaderText="Created By" />

        <asp:BoundField
            DataField="Status"
            HeaderText="Status" />

        <asp:TemplateField HeaderText="Comment">
            <ItemTemplate>
                <%#: GetCommentPreview(Eval("CommentText")) %>
            </ItemTemplate>
        </asp:TemplateField>

        <asp:TemplateField HeaderText="Action">
            <ItemTemplate>
                <a href='<%# GetCommentUrl(
                    Eval("ReportId"),
                    Eval("CommentId")) %>'>
                    Open
                </a>
            </ItemTemplate>
        </asp:TemplateField>

    </Columns>
</asp:GridView>
```

### Important settings

#### `AllowPaging="False"`

Do not use GridView paging together with client-side DataTables paging.

GridView server paging renders only the current page of rows into the HTML. JavaScript cannot filter records that were never rendered.

#### `EnableViewState="False"`

For a read-only dashboard, ViewState is usually unnecessary.

Disabling it reduces the size of the page and avoids sending a serialized copy of GridView state back to the browser.

#### `ClientIDMode="Static"`

This ensures the browser receives a predictable table ID:

```html
<table id="gvComments">
```

Without this setting, Web Forms may generate a longer client ID.

---

## 8. Generate a Proper Table Header

DataTables works best when the GridView renders its header inside a `<thead>` element.

Use:

```csharp
protected void gvComments_PreRender(object sender, EventArgs e)
{
    if (gvComments.HeaderRow != null)
    {
        gvComments.HeaderRow.TableSection =
            TableRowSection.TableHeader;
    }
}
```

The browser will then receive a structure similar to:

```html
<table id="gvComments">
    <thead>
        <tr>
            <th>Report ID</th>
            <th>Comment ID</th>
            <th>Created Date</th>
            <th>Created By</th>
            <th>Status</th>
            <th>Comment</th>
            <th>Action</th>
        </tr>
    </thead>
    <tbody>
        ...
    </tbody>
</table>
```

---

## 9. Data Loading in Code-Behind

Example:

```csharp
private void LoadCommentDashboard()
{
    int currentUserId = GetCurrentUserId();

    DataTable comments =
        CommentRepository.GetDashboardComments(currentUserId);

    gvComments.DataSource = comments;
    gvComments.DataBind();

    lblTotalComments.Text =
        comments.Rows.Count.ToString(
            System.Globalization.CultureInfo.InvariantCulture);

    lblLastRefreshed.Text =
        DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
}
```

The repository should:

- Use a parameterized `SqlCommand`
- Set `CommandType.StoredProcedure`
- Open the connection as late as possible
- Close and dispose of the connection immediately after use
- Avoid dynamic SQL unless it is truly necessary

Example repository pattern:

```csharp
public static DataTable GetDashboardComments(int currentUserId)
{
    DataTable table = new DataTable();

    using (SqlConnection connection =
        new SqlConnection(
            ConfigurationManager
                .ConnectionStrings["ApplicationDb"]
                .ConnectionString))
    using (SqlCommand command =
        new SqlCommand(
            "dbo.sp_GetCommentDashboard",
            connection))
    {
        command.CommandType =
            CommandType.StoredProcedure;

        command.Parameters.Add(
            "@CurrentUserId",
            SqlDbType.Int).Value = currentUserId;

        using (SqlDataAdapter adapter =
            new SqlDataAdapter(command))
        {
            adapter.Fill(table);
        }
    }

    return table;
}
```

---

## 10. Client-Side Pagination

DataTables should handle pagination.

Recommended default:

- 30 rows per page
- User choices: 10, 30, 50, and 100 rows
- Do not initially include an unlimited `All` option unless the comment text is very short

Example:

```javascript
$(document).ready(function () {
    const table = $('#gvComments').DataTable({
        pageLength: 30,

        lengthMenu: [
            [10, 30, 50, 100],
            [10, 30, 50, 100]
        ],

        order: [
            [2, 'desc']
        ],

        autoWidth: false,

        stateSave: true,

        language: {
            search: 'Search:',
            lengthMenu: 'Show _MENU_ comments per page',
            info: 'Showing _START_ to _END_ of _TOTAL_ comments',
            infoFiltered: '(filtered from _MAX_ total comments)',
            zeroRecords: 'No matching comments found',
            paginate: {
                previous: 'Previous',
                next: 'Next'
            }
        }
    });
});
```

### Why not use `All` by default?

Even though 500 rows is manageable, displaying every row at once can create:

- A very long page
- More browser layout work
- Poor usability
- Excessive rendering if comments contain long text

A maximum of 100 rows per page is a reasonable first version.

---

## 11. Comment Preview Instead of Full Comment Text

The dashboard should display a preview, not the complete comment body.

Example:

```csharp
protected string GetCommentPreview(object commentText)
{
    string text = Convert.ToString(commentText);

    if (string.IsNullOrWhiteSpace(text))
    {
        return string.Empty;
    }

    const int maximumLength = 150;

    if (text.Length <= maximumLength)
    {
        return text;
    }

    return text.Substring(0, maximumLength) + "...";
}
```

The full comment can be displayed on the details page.

This improves:

- Page load size
- Browser rendering performance
- Dashboard readability
- Row height consistency

---

## 12. Filter Controls

Suggested controls:

```html
<div class="dashboard-filters">

    <label for="txtReportId">Report ID</label>
    <input
        type="text"
        id="txtReportId"
        placeholder="Enter Report ID" />

    <label for="txtCommentId">Comment ID</label>
    <input
        type="text"
        id="txtCommentId"
        placeholder="Enter Comment ID" />

    <label for="ddlStatus">Status</label>
    <select id="ddlStatus">
        <option value="">All Statuses</option>
        <option value="Open">Open</option>
        <option value="In Progress">In Progress</option>
        <option value="Waiting">Waiting</option>
        <option value="Resolved">Resolved</option>
        <option value="Closed">Closed</option>
    </select>

    <label for="txtFromDate">From</label>
    <input type="date" id="txtFromDate" />

    <label for="txtToDate">To</label>
    <input type="date" id="txtToDate" />

    <button type="button" id="btnClearFilters">
        Clear Filters
    </button>

</div>
```

---

## 13. Column Indexes

For the sample GridView, the column indexes are:

| Index | Column |
|---:|---|
| 0 | Report ID |
| 1 | Comment ID |
| 2 | Created Date |
| 3 | Created By |
| 4 | Status |
| 5 | Comment |
| 6 | Action |

These indexes are used by the DataTables API.

A future refactor should consider assigning column names in a centralized JavaScript configuration so that changes to the table structure do not silently break filtering.

---

## 14. Report ID, Comment ID, and Status Filters

Example:

```javascript
$(document).ready(function () {
    const table = $('#gvComments').DataTable({
        pageLength: 30,

        lengthMenu: [
            [10, 30, 50, 100],
            [10, 30, 50, 100]
        ],

        order: [
            [2, 'desc']
        ],

        stateSave: true
    });

    $('#txtReportId').on('input', function () {
        table
            .column(0)
            .search(this.value.trim(), false, false)
            .draw();
    });

    $('#txtCommentId').on('input', function () {
        table
            .column(1)
            .search(this.value.trim(), false, false)
            .draw();
    });

    $('#ddlStatus').on('change', function () {
        const status = this.value;

        if (!status) {
            table
                .column(4)
                .search('')
                .draw();

            return;
        }

        const exactStatus =
            '^' +
            $.fn.dataTable.util.escapeRegex(status) +
            '$';

        table
            .column(4)
            .search(exactStatus, true, false)
            .draw();
    });
});
```

The status filter uses an exact regular-expression match.

This prevents selecting `Open` from accidentally matching another value such as `Reopened`.

---

## 15. Date Range Filter

Dates should be rendered in ISO format:

```text
yyyy-MM-dd
```

For example:

```text
2026-07-07
```

ISO date strings can be safely compared as strings when all values use the same format.

Example DataTables custom filter:

```javascript
$.fn.dataTable.ext.search.push(
    function (settings, rowData) {
        if (settings.nTable.id !== 'gvComments') {
            return true;
        }

        const fromDate =
            document.getElementById('txtFromDate').value;

        const toDate =
            document.getElementById('txtToDate').value;

        const rowDate = rowData[2];

        if (!rowDate) {
            return false;
        }

        if (fromDate && rowDate < fromDate) {
            return false;
        }

        if (toDate && rowDate > toDate) {
            return false;
        }

        return true;
    }
);
```

Redraw the table when either date changes:

```javascript
$('#txtFromDate, #txtToDate').on(
    'change',
    function () {
        table.draw();
    }
);
```

---

## 16. Complete Client-Side Initialization Example

```javascript
$(document).ready(function () {
    const table = $('#gvComments').DataTable({
        pageLength: 30,

        lengthMenu: [
            [10, 30, 50, 100],
            [10, 30, 50, 100]
        ],

        order: [
            [2, 'desc']
        ],

        autoWidth: false,
        stateSave: true,

        language: {
            search: 'Search:',
            lengthMenu: 'Show _MENU_ comments per page',
            info: 'Showing _START_ to _END_ of _TOTAL_ comments',
            infoFiltered: '(filtered from _MAX_ total comments)',
            zeroRecords: 'No matching comments found',
            paginate: {
                previous: 'Previous',
                next: 'Next'
            }
        }
    });

    $.fn.dataTable.ext.search.push(
        function (settings, rowData) {
            if (settings.nTable.id !== 'gvComments') {
                return true;
            }

            const fromDate =
                document.getElementById('txtFromDate').value;

            const toDate =
                document.getElementById('txtToDate').value;

            const rowDate = rowData[2];

            if (!rowDate) {
                return false;
            }

            if (fromDate && rowDate < fromDate) {
                return false;
            }

            if (toDate && rowDate > toDate) {
                return false;
            }

            return true;
        }
    );

    $('#txtReportId').on('input', function () {
        table
            .column(0)
            .search(this.value.trim(), false, false)
            .draw();
    });

    $('#txtCommentId').on('input', function () {
        table
            .column(1)
            .search(this.value.trim(), false, false)
            .draw();
    });

    $('#ddlStatus').on('change', function () {
        const status = this.value;

        if (!status) {
            table
                .column(4)
                .search('')
                .draw();

            return;
        }

        const exactStatus =
            '^' +
            $.fn.dataTable.util.escapeRegex(status) +
            '$';

        table
            .column(4)
            .search(exactStatus, true, false)
            .draw();
    });

    $('#txtFromDate, #txtToDate').on(
        'change',
        function () {
            table.draw();
        }
    );

    $('#btnClearFilters').on('click', function () {
        $('#txtReportId').val('');
        $('#txtCommentId').val('');
        $('#ddlStatus').val('');
        $('#txtFromDate').val('');
        $('#txtToDate').val('');

        table.search('');
        table.columns().search('');
        table.draw();
    });
});
```

---

## 17. State Preservation

The setting:

```javascript
stateSave: true
```

allows DataTables to preserve information such as:

- Current page number
- Selected page size
- Sort order
- Built-in search text
- Column search state

This is useful when a user opens a comment and later returns to the dashboard.

Custom external filter controls may need additional logic if their visible values must also be restored.

A simple first version can preserve DataTables state but reset custom fields after a full page reload.

---

## 18. URL Generation

The Action URL should be generated on the server.

Example:

```csharp
protected string GetCommentUrl(
    object reportId,
    object commentId)
{
    string reportValue =
        Convert.ToString(
            reportId,
            System.Globalization.CultureInfo.InvariantCulture);

    string commentValue =
        Convert.ToString(
            commentId,
            System.Globalization.CultureInfo.InvariantCulture);

    return ResolveUrl(
        "~/CommentDetails.aspx" +
        "?reportId=" +
        HttpUtility.UrlEncode(reportValue) +
        "&commentId=" +
        HttpUtility.UrlEncode(commentValue));
}
```

The generated link may look like:

```text
CommentDetails.aspx?reportId=1025&commentId=778
```

Server-side URL generation improves consistency, but it does not by itself provide security.

---

## 19. Authorization on the Details Page

The details page must validate access again.

A user can manually modify a query string, even if the original URL was generated by the server.

Example validation flow:

```csharp
int currentUserId = GetCurrentUserId();
int reportId = ParseRequiredInt(Request.QueryString["reportId"]);
int commentId = ParseRequiredInt(Request.QueryString["commentId"]);

bool canAccess =
    CommentRepository.UserCanAccessComment(
        currentUserId,
        reportId,
        commentId);

if (!canAccess)
{
    Response.StatusCode = 403;
    Response.End();
    return;
}
```

The repository should confirm that:

- The comment exists
- The report exists
- The comment belongs to the report
- The current user is authorized to view the report
- The record has not been deleted or hidden

---

## 20. Cross-Site Scripting Protection

Comment text is user-entered data and must be HTML encoded.

This syntax performs encoding:

```aspx
<%#: Eval("CommentText") %>
```

The same applies to preview text:

```aspx
<%#: GetCommentPreview(Eval("CommentText")) %>
```

Do not use raw output for user-entered comment text unless the application has a trusted and carefully sanitized rich-text implementation.

This protects against stored cross-site scripting attacks.

---

## 21. Do Not Use JavaScript for Security

JavaScript filters only change what the user sees.

They do not remove data from the downloaded page.

If unauthorized records are returned and then hidden with JavaScript, a user can still inspect them through:

- Browser developer tools
- Page source
- The Network panel
- JavaScript console commands
- Removing CSS or HTML attributes

Therefore:

> The stored procedure must return only authorized records.

Client-side filtering is a usability feature, not an access-control feature.

---

## 22. Refresh Strategy

The initial page represents a snapshot of the data at the moment it was loaded.

If another user changes a comment after the page has loaded, the current browser will not automatically know about the change.

Recommended first-version solution:

- Add a `Refresh Data` link or button
- Reload the dashboard
- Display a `Last refreshed` timestamp

Simple link:

```html
<a href="CommentDashboard.aspx">
    Refresh Data
</a>
```

This avoids unnecessary Web Forms postback behavior.

Display example:

```text
Last refreshed: 2026-07-07 22:30:00
```

An automatic refresh interval should not be introduced unless there is a clear business requirement. Frequent automatic refreshes would recreate the repeated database load that this architecture is intended to avoid.

---

## 23. Avoid Storing the DataTable in ViewState

Do not do this:

```csharp
ViewState["CommentData"] = comments;
```

ViewState is serialized into the page and sent to the browser.

Storing a large `DataTable` in ViewState would greatly increase:

- HTML response size
- Postback request size
- Serialization cost
- Page load time

The rendered HTML already contains the rows needed for client-side filtering.

---

## 24. Avoid Storing the Full DataTable in Session

Do not use Session as the default cache for the complete dashboard dataset:

```csharp
Session["CommentData"] = comments;
```

Potential problems include:

- One copy per user
- Increased server memory usage
- Stale data
- More complex behavior in a web farm
- Session timeout issues
- Synchronization problems

For approximately 500 rows, a fresh database query each time the user opens or refreshes the dashboard is normally simpler and safer.

---

## 25. Avoid Using UpdatePanel for Frequent Filtering

An ASP.NET Web Forms `UpdatePanel` may appear to provide AJAX behavior, but it can still submit:

- ViewState
- Control state
- Form fields
- Page lifecycle processing
- Partial HTML rendering

For the current 500-row requirement, client-side DataTables filtering is lighter and simpler.

If server-side filtering becomes necessary later, use a JSON endpoint such as:

- ASP.NET Web API 2
- An `.ashx` handler
- A static WebMethod
- A dedicated service endpoint

---

## 26. Dashboard Summary Cards

The dashboard may show summary values such as:

```text
Total Comments
Open
In Progress
Waiting
Resolved
Closed
```

There are two possible meanings for these values:

### Dataset totals

These values represent the complete 500-row result set.

### Filtered totals

These values represent only the rows matching the current client-side filters.

The UI should clearly indicate which meaning is used.

A mature design may display both:

```text
Open: 12 shown / 38 total
```

Filtered counts can be recalculated after every DataTables draw event.

---

## 27. Suggested User Interface

Recommended page layout:

```text
------------------------------------------------------------
Comment Manager Dashboard
Last refreshed: 2026-07-07 22:30:00     [Refresh Data]
------------------------------------------------------------

[Total] [Open] [In Progress] [Waiting] [Resolved] [Closed]

Report ID:  [________]
Comment ID: [________]
Status:     [All Statuses v]
From:       [yyyy-mm-dd]
To:         [yyyy-mm-dd]
             [Clear Filters]

Show [30 v] comments per page                  Search: [____]

------------------------------------------------------------
Report | Comment | Date | Created By | Status | Preview | Open
------------------------------------------------------------
...
------------------------------------------------------------

Previous | 1 | 2 | 3 | ... | Next
```

---

## 28. Performance Expectations

With approximately 500 rows, this design should perform well when:

- The stored procedure is indexed appropriately
- The returned columns are limited to what the dashboard needs
- Full large comment bodies are not rendered
- ViewState is disabled for the GridView
- Images and large attachments are not embedded in the table
- DataTables is initialized once
- Duplicate JavaScript event handlers are avoided

The number of rows alone is not the only factor. The size of each row matters.

A table containing 500 short records is very different from a table containing 500 comments with several thousand characters each.

---

## 29. Database Index Considerations

Indexes should support the authorization and ordering logic.

Possible index areas include:

- `Comments.ReportId`
- `Comments.CreatedDate`
- `Comments.Status`
- `Comments.IsDeleted`
- `ReportReviewers.UserId`
- `ReportReviewers.ReportId`

The exact index design must be based on:

- Existing primary keys
- Existing clustered indexes
- Actual table size
- Query execution plans
- Insert and update frequency
- Other application queries

Do not create overlapping indexes without checking existing indexes and execution plans.

---

## 30. Data Freshness Expectations

This design favors fast interaction over real-time synchronization.

The expected behavior is:

- Data is current when the page loads
- Filters operate against that loaded snapshot
- Data remains unchanged until the page is refreshed
- The user can manually refresh to retrieve updates

This is usually acceptable for a comment management dashboard unless the business requires real-time collaboration.

If real-time updates are required later, possible options include:

- Timed AJAX refresh
- SignalR
- Row-level refresh
- Notification indicators

These features are not necessary for the initial version.

---

## 31. Scaling Threshold and Future Upgrade

The current design is appropriate for approximately 500 records.

A server-side solution should be reconsidered if:

- Typical results grow into several thousand rows
- Individual comments become very large
- Initial page load becomes slow
- Browser filtering becomes noticeably delayed
- Memory use becomes excessive on lower-powered client devices
- Users commonly request very broad historical ranges
- The query begins returning tens of thousands of rows

At that point, DataTables can be changed to server-side mode:

```javascript
$('#gvComments').DataTable({
    processing: true,
    serverSide: true,
    ajax: '/api/comments/search'
});
```

The endpoint would accept parameters such as:

```json
{
  "reportId": 1025,
  "commentId": null,
  "status": "Open",
  "fromDate": "2026-06-01",
  "toDate": "2026-07-07",
  "pageNumber": 1,
  "pageSize": 30,
  "sortColumn": "CreatedDate",
  "sortDirection": "DESC"
}
```

SQL Server would then perform filtering, sorting, and pagination.

---

## 32. Recommended First-Version Decision

The recommended first version is:

| Concern | Decision |
|---|---|
| Initial data retrieval | Execute one stored procedure when the dashboard opens |
| Expected dataset | Approximately 500 authorized rows |
| GridView server paging | Disabled |
| Client-side paging | DataTables |
| Default page size | 30 rows |
| Page-size options | 10, 30, 50, 100 |
| Client-side filtering | Report ID, Comment ID, status, date range, text |
| Sorting | DataTables |
| ViewState | Disabled for the GridView |
| Full comment body | Not displayed in the dashboard |
| Comment preview | Approximately 150 characters |
| URL generation | Server-side |
| Authorization | Stored procedure and details page |
| Data refresh | Manual refresh link or button |
| DataTable in Session | Not recommended |
| DataTable in ViewState | Not allowed |
| Future scaling | Migrate DataTables to server-side mode |

---

## 33. Final Recommendation

For the current requirement, the mature and proportionate solution is:

> Use ASP.NET Web Forms to load approximately 500 authorized comment records when the dashboard is opened. Bind those records to a read-only GridView, disable GridView paging and ViewState, and use DataTables for client-side filtering, sorting, page-size selection, and pagination. Display only a short comment preview, generate action URLs on the server, enforce authorization in SQL and again on the details page, and provide a manual refresh option for updated data.

This solution provides:

- Good user experience
- Low implementation complexity
- Minimal repeated server traffic
- Clear security boundaries
- A straightforward upgrade path if the data volume increases
