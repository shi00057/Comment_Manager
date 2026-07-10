# Comment Manager Dashboard Design Proposal

## 1. Purpose

This document describes a proposed design for an internal **Comment Manager Dashboard** built on **ASP.NET Web Forms / .NET Framework** with a **SQL Server stored procedure** as the data source.

The purpose of this dashboard is to help management users review, filter, prioritize, and navigate current active report comments.

The dashboard is **not** intended to be a full comment editing page, a historical archive, or a replacement for the existing report/comment detail page. It should mainly work as a lightweight management dashboard and navigation tool.

---

## 2. Business Scope

### 2.1 Active Workload Dashboard

The Comment Manager Dashboard should be treated as a **current active workload dashboard**.

Each row displayed on the dashboard represents comment-related metadata for a report that is still active in the review process.

Once a report is reviewed, finalized, archived, or otherwise closed at the report level, that report is no longer returned by the stored procedure.

Therefore, the dashboard result set is dynamic:

- New rows may appear when active reports receive comments.
- Existing rows may disappear when reports are archived or closed.
- The total row count is not a historical total.
- The dashboard should not be interpreted as a cumulative comment archive.

Recommended business wording:

```text
The dashboard shows the current active comment workload for non-archived reports.
Archived or closed reports are excluded from the stored procedure result.
```

### 2.2 Comment-Level and Report-Level Thinking

Each report may contain multiple comments. Because of this, the dashboard should support both:

1. **Comment-level management**
   - Which individual comment needs attention?
   - Who replied last?
   - Is this comment waiting for someone?
   - Is it overdue?

2. **Report-level management**
   - Which active report has the most comments?
   - Which report has multiple unresolved or overdue comments?
   - Is a report becoming a workload hotspot?
   - How many active comments are associated with each report?

The report-level comment count is an important feature because it helps managers identify reports that require more attention.

---

## 3. Current Assumptions

The first version of the dashboard is based on these assumptions:

- The application is an existing ASP.NET Web Forms application.
- The dashboard is used by a small number of internal management users.
- The SQL Server stored procedure does not need filter parameters in the first version.
- The stored procedure returns metadata only, not full comment bodies.
- Full comment content and real comment actions are handled on a separate report/comment detail page.
- The expected result size is only a few hundred metadata rows.
- The dashboard does not require real-time synchronization.
- JavaScript filtering is for user experience only, not for security.

---

## 4. Recommended Architecture

The recommended first-version architecture is:

```text
SQL Server Stored Procedure
        ↓
ASP.NET Web Forms Code-Behind
        ↓
DataTable
        ↓
GridView
        ↓
HTML table with data-* attributes on each row
        ↓
JavaScript local filtering, grouping, and summary calculation
        ↓
Open link to report/comment detail page
```

The page should load all active comment metadata once when the page is requested.

After the page is loaded in the browser, the following actions should be handled locally by JavaScript:

- Filtering
- Keyword searching
- Counting visible rows
- Report-level grouping
- Summary panel updates
- Selected-row detail display
- Priority and aging summary

This avoids repeated server requests for every filter action.

---

## 5. Data Source Design

### 5.1 Stored Procedure Behavior

The stored procedure should return only active report/comment metadata.

Important rule:

```text
If a report is archived or closed at the report level, it should not be returned by the stored procedure.
```

This means the dashboard naturally shrinks when reports are archived.

### 5.2 Recommended Stored Procedure Result Fields

The stored procedure can return one row per active comment.

Recommended fields:

```text
ReportId
ReportTitle
ReportStatus
ReportCreatedDate
ReportLastUpdatedDate
CommentId
CommentStatus
ReviewerId
ReviewerName
LastReplyDate
LastReplyBy
IsNoReply
IsWaitingReply
IsOverdue
OpenUrl
```

Optional fields:

```text
DaysSinceLastReply
PriorityLevel
AssignedTo
ReportOwner
ReportCategory
ReportDueDate
```

### 5.3 Optional Report-Level Precomputed Fields

If it is easy to calculate in SQL, the stored procedure may also return report-level counts for each row:

```text
CommentCountForReport
OpenCommentCountForReport
OverdueCommentCountForReport
NoReplyCommentCountForReport
WaitingReplyCommentCountForReport
```

However, these counts can also be calculated in JavaScript in the first version.

A practical first version is:

```text
Stored procedure returns one row per active comment.
JavaScript groups visible rows by ReportId and calculates report-level statistics.
```

---

## 6. UI Layout

The recommended layout is a two-column dashboard.

```text
┌──────────────────────────────────────────────────────┬──────────────────────────────┐
│ Left Panel                                           │ Right Panel                  │
│                                                      │                              │
│ Main GridView Result Table                           │ Filter Panel                 │
│ - Report ID                                          │ - Comment Status             │
│ - Report Title                                       │ - Reviewer                   │
│ - Comment Count in Report                            │ - Date From / Date To        │
│ - Comment ID                                         │ - Keyword                    │
│ - Comment Status                                     │ - No Reply Only              │
│ - Reviewer                                           │ - Waiting Reply Only         │
│ - Last Reply Date                                    │ - Overdue Only               │
│ - Last Reply By                                      │ - Minimum Comments / Report  │
│ - Days Since Last Reply                              │ - Search / Reset / Refresh   │
│ - Priority                                           │                              │
│ - Open Link                                          │ Current View Summary         │
│                                                      │ Report-Level Summary         │
│                                                      │ Aging / Priority Summary     │
│                                                      │ Top Reports                  │
│                                                      │ Top Reviewers                │
│                                                      │ Selected Row Detail          │
└──────────────────────────────────────────────────────┴──────────────────────────────┘
```

The left side should focus on the main table.

The right side should contain:

- Filters
- Current visible result summary
- Report-level workload summary
- Aging and priority information
- Selected row details

---

## 7. Recommended GridView Columns

The GridView should display one row per active comment.

Recommended columns:

```text
Report ID
Report Title
Comment Count in Report
Comment ID
Comment Status
Reviewer
Last Reply By
Last Reply Date
Days Since Last Reply
Priority
Open Link
```

The `Comment Count in Report` column helps users quickly identify whether an individual comment belongs to a report with many active comments.

Optional columns:

```text
Open Comments in Report
Overdue Comments in Report
No Reply Comments in Report
Waiting Reply Comments in Report
Assigned To
Report Owner
```

If the table becomes too wide, report-level details should be shown in the right-side selected report summary instead of additional table columns.

---

## 8. Summary Metrics

The dashboard should avoid wording that suggests historical accumulation.

Avoid these labels unless the stored procedure actually returns historical data:

```text
Total Historical Comments
All Comments
Closed Reports
Archived Reports
```

Recommended top summary cards:

```text
Active Reports
Active Comments
Visible Reports
Visible Comments
Reports With Overdue Comments
Reports With No Reply Comments
Reports With Waiting Reply Comments
Oldest Pending Comment
```

Example:

```text
Active Reports: 38
Active Comments: 126
Reports With Overdue Comments: 7
No Reply Comments: 12
Waiting Reply Comments: 31
Oldest Pending Comment: 18 days
```

Important definition:

```text
Active Comments = comments currently returned by the stored procedure.
Archived report comments = not included in this dashboard.
```

---

## 9. Handling Closed Status

If archived reports are excluded by the stored procedure, the dashboard should not show a general `Closed Reports` count.

That would be misleading because closed or archived reports are outside the dashboard result set.

If comment-level status can still be closed while the report remains active, the dashboard may show:

```text
Closed Comments in Active Reports
```

But it should not show:

```text
Closed Reports
```

unless the stored procedure explicitly returns closed reports.

Recommended rule:

```text
Closed comment count only applies to comments inside currently active reports.
Archived reports are outside the dashboard scope.
```

---

## 10. Filter Design

All filter conditions should be evaluated together using AND logic by default.

Recommended filters:

```text
Comment Status
Reviewer
Last Reply Date From
Last Reply Date To
Keyword
No Reply Only
Waiting Reply Only
Overdue Only
Minimum Comments Per Report
Report ID
Comment ID
```

### 10.1 Minimum Comments Per Report

This is a useful report-level filter.

Examples:

```text
Show reports with 3 or more active comments.
Show reports with 5 or more active comments.
```

This helps managers identify complex reports or reports with concentrated comment activity.

### 10.2 Filter Trigger

Recommended first-version behavior:

- `Search` button applies all current filter values.
- `Reset` button clears client-side filters and shows all loaded rows.
- `Refresh` button reloads the page and re-executes the stored procedure.
- Dropdown lists and checkboxes may optionally trigger filtering automatically.
- Keyword textbox should trigger filtering only on `Search` button or Enter key, not on every keystroke.

After clicking `Search`, filter values should remain visible.

Only `Reset` should clear the filter controls.

---

## 11. Reset vs Refresh

The page should provide both Reset and Refresh actions.

### Reset

Reset means:

```text
Clear client-side filters and show all rows currently loaded in the browser.
```

Reset does not request new data from the server.

### Refresh

Refresh means:

```text
Reload the page and execute the stored procedure again.
```

Refresh is important because the dashboard data is dynamic. A report may disappear from the dashboard after being archived or closed.

Recommended wording:

```text
Reset = reset the current browser view.
Refresh = get the latest active report/comment data from the database.
```

---

## 12. data-* Attribute Strategy

ASP.NET GridView generates client-side IDs that may depend on naming containers, row indexes, sorting, paging, or rebinding. JavaScript should not depend on generated IDs such as:

```text
GridView1_ctl02_lblStatus
GridView1_ctl03_lblStatus
```

JavaScript should also avoid depending on column indexes such as:

```javascript
row.cells[3].innerText
```

This is fragile because the JavaScript may break if a new column is added or the column order changes.

Instead, the server-side `RowDataBound` event should add stable business metadata to each `<tr>` using `data-*` attributes.

Example generated row:

```html
<tr
    data-report-id="1008"
    data-report-title="Audit Review 1008"
    data-report-comment-count="9"
    data-report-open-comment-count="6"
    data-report-overdue-count="3"
    data-comment-id="5001"
    data-comment-status="WaitingReply"
    data-reviewer-id="25"
    data-reviewer-name="John Smith"
    data-last-reply-date="2026-07-04"
    data-last-reply-by="Mary"
    data-no-reply="false"
    data-waiting-reply="true"
    data-overdue="true"
    data-search="1008 audit review 1008 5001 waitingreply john smith mary">
</tr>
```

Then JavaScript can use stable fields:

```javascript
row.dataset.reportId
row.dataset.commentId
row.dataset.commentStatus
row.dataset.reviewerId
row.dataset.lastReplyDate
row.dataset.overdue
```

---

## 13. What Should Be Stored in data-* Attributes

Only short metadata needed for filtering, counting, and summary display should be stored in `data-*`.

Recommended fields:

```text
Report ID
Report title
Report-level comment count
Comment ID
Comment status
Reviewer ID
Reviewer name
Last reply date
Last reply by
No-reply flag
Waiting-reply flag
Overdue flag
Search text made from short metadata fields
Open URL
```

Do not store:

```text
Full comment body
Sensitive private information
Long report content
Large text fields
Data that the current user should not be allowed to see
```

Anything rendered into HTML or `data-*` attributes can be inspected in browser developer tools.

---

## 14. Right-Side Reading Assistant

The right-side panel should not simply repeat what the filter already shows.

Its purpose is to help managers understand the current filtered result and identify priority items faster.

The right-side assistant should primarily summarize the current visible rows, not only the original full dataset.

### 14.1 Current View Summary

Example:

```text
Showing Comments: 28 of 126
Showing Reports: 9 of 38
No Reply: 8
Waiting Reply: 12
Overdue: 5
```

### 14.2 Report-Level Summary

Example:

```text
Reports Visible: 9
Reports With Overdue Comments: 3
Reports With No Reply Comments: 4
Top Report: Report 1008 with 9 active comments
```

### 14.3 Aging / Priority Summary

Example:

```text
Over 7 days: 9
Over 14 days: 3
Oldest pending item: 18 days
Updated today: 6
```

### 14.4 Top Reports

Example:

```text
Top Reports by Active Comment Count

Report 1008: 9 comments
- Waiting Reply: 4
- No Reply: 2
- Overdue: 3

Report 1021: 6 comments
- Waiting Reply: 2
- No Reply: 1
- Overdue: 1

Report 1035: 5 comments
- Waiting Reply: 3
- No Reply: 0
- Overdue: 2
```

This is useful because it identifies which reports are creating the most comment-management workload.

### 14.5 Top Reviewers

Example:

```text
Top Reviewers

John Smith: 9 comments
Mary Lee: 6 comments
David Chen: 4 comments
```

This can help identify workload concentration by reviewer.

### 14.6 Selected Row Detail

When the user clicks a row in the GridView, the right-side panel should show both comment-level detail and report-level context.

Example:

```text
Selected Comment

Report ID: 1008
Report Title: Audit Review 1008
Comment ID: 5001
Status: Waiting Reply
Reviewer: John Smith
Last Reply: 2026-07-04
Days Waiting: 5

Report Context

Total Active Comments in This Report: 9
Waiting Reply: 4
No Reply: 2
Overdue: 3

Open Report / Comment
```

This helps the user understand whether the selected comment is isolated or part of a larger report-level issue.

---

## 15. Server-Side Implementation Concept

The Web Forms page should bind the GridView during initial page load.

```csharp
protected void Page_Load(object sender, EventArgs e)
{
    if (!IsPostBack)
    {
        BindCommentDashboard();
    }
}

private void BindCommentDashboard()
{
    DataTable dt = GetCommentDashboardDataFromStoredProcedure();

    gvComments.DataSource = dt;
    gvComments.DataBind();
}
```

The GridView can use `EnableViewState="false"` if server-side control state is not needed after rendering.

```aspx
<asp:GridView
    ID="gvComments"
    runat="server"
    AutoGenerateColumns="False"
    EnableViewState="false"
    CssClass="comment-grid"
    OnRowDataBound="gvComments_RowDataBound">
</asp:GridView>
```

---

## 16. RowDataBound Concept

The `RowDataBound` event should attach metadata to each data row.

```csharp
protected void gvComments_RowDataBound(object sender, GridViewRowEventArgs e)
{
    if (e.Row.RowType != DataControlRowType.DataRow)
    {
        return;
    }

    DataRowView row = (DataRowView)e.Row.DataItem;

    string reportId = Convert.ToString(row["ReportId"]);
    string reportTitle = Convert.ToString(row["ReportTitle"]);
    string commentId = Convert.ToString(row["CommentId"]);
    string commentStatus = Convert.ToString(row["CommentStatus"]);
    string reviewerId = Convert.ToString(row["ReviewerId"]);
    string reviewerName = Convert.ToString(row["ReviewerName"]);
    string lastReplyBy = Convert.ToString(row["LastReplyBy"]);

    string lastReplyDateIso = "";

    if (row["LastReplyDate"] != DBNull.Value)
    {
        DateTime lastReplyDate = Convert.ToDateTime(row["LastReplyDate"]);
        lastReplyDateIso = lastReplyDate.ToString("yyyy-MM-dd");
    }

    bool isOverdue = row["IsOverdue"] != DBNull.Value && Convert.ToBoolean(row["IsOverdue"]);
    bool isNoReply = row["IsNoReply"] != DBNull.Value && Convert.ToBoolean(row["IsNoReply"]);
    bool isWaitingReply = row["IsWaitingReply"] != DBNull.Value && Convert.ToBoolean(row["IsWaitingReply"]);

    e.Row.Attributes["data-report-id"] = reportId;
    e.Row.Attributes["data-report-title"] = reportTitle;
    e.Row.Attributes["data-comment-id"] = commentId;
    e.Row.Attributes["data-comment-status"] = commentStatus;
    e.Row.Attributes["data-reviewer-id"] = reviewerId;
    e.Row.Attributes["data-reviewer-name"] = reviewerName;
    e.Row.Attributes["data-last-reply-date"] = lastReplyDateIso;
    e.Row.Attributes["data-last-reply-by"] = lastReplyBy;
    e.Row.Attributes["data-no-reply"] = isNoReply ? "true" : "false";
    e.Row.Attributes["data-waiting-reply"] = isWaitingReply ? "true" : "false";
    e.Row.Attributes["data-overdue"] = isOverdue ? "true" : "false";

    string searchText = string.Join(" ",
        reportId,
        reportTitle,
        commentId,
        commentStatus,
        reviewerName,
        lastReplyBy,
        lastReplyDateIso
    );

    e.Row.Attributes["data-search"] = searchText.ToLowerInvariant();
}
```

---

## 17. Client-Side Filtering Concept

JavaScript should always scan all original rows, not only currently visible rows.

This avoids a common bug where the second filter is applied only to the previous filtered result.

```javascript
function getAllRows() {
    return Array.from(document.querySelectorAll("#gvComments tr[data-report-id]"));
}

function applyFilter() {
    const statusValue = document.getElementById("filterStatus").value;
    const reviewerValue = document.getElementById("filterReviewer").value;
    const dateFrom = document.getElementById("filterDateFrom").value;
    const dateTo = document.getElementById("filterDateTo").value;
    const keyword = document.getElementById("filterKeyword").value.trim().toLowerCase();
    const minCommentsPerReport = parseInt(document.getElementById("filterMinCommentsPerReport").value || "0", 10);

    const noReplyOnly = document.getElementById("filterNoReply").checked;
    const waitingReplyOnly = document.getElementById("filterWaitingReply").checked;
    const overdueOnly = document.getElementById("filterOverdue").checked;

    const rows = getAllRows();

    const reportCounts = buildReportCounts(rows);

    rows.forEach(row => {
        const rowStatus = row.dataset.commentStatus || "";
        const rowReviewerId = row.dataset.reviewerId || "";
        const rowDate = row.dataset.lastReplyDate || "";
        const rowSearch = row.dataset.search || "";
        const rowNoReply = row.dataset.noReply === "true";
        const rowWaitingReply = row.dataset.waitingReply === "true";
        const rowOverdue = row.dataset.overdue === "true";
        const reportId = row.dataset.reportId || "";

        let matched = true;

        if (statusValue && rowStatus !== statusValue) {
            matched = false;
        }

        if (reviewerValue && rowReviewerId !== reviewerValue) {
            matched = false;
        }

        if (dateFrom && rowDate && rowDate < dateFrom) {
            matched = false;
        }

        if (dateTo && rowDate && rowDate > dateTo) {
            matched = false;
        }

        if (keyword && !rowSearch.includes(keyword)) {
            matched = false;
        }

        if (noReplyOnly && !rowNoReply) {
            matched = false;
        }

        if (waitingReplyOnly && !rowWaitingReply) {
            matched = false;
        }

        if (overdueOnly && !rowOverdue) {
            matched = false;
        }

        if (minCommentsPerReport > 0 && (reportCounts.get(reportId) || 0) < minCommentsPerReport) {
            matched = false;
        }

        row.classList.toggle("hidden-by-filter", !matched);
    });

    updateSummaryPanel();
}
```

---

## 18. Report-Level Grouping in JavaScript

JavaScript should calculate report-level statistics from all currently visible rows.

```javascript
function getVisibleRows() {
    return getAllRows().filter(row => !row.classList.contains("hidden-by-filter"));
}

function buildReportCounts(rows) {
    const counts = new Map();

    rows.forEach(row => {
        const reportId = row.dataset.reportId || "";

        if (!reportId) {
            return;
        }

        counts.set(reportId, (counts.get(reportId) || 0) + 1);
    });

    return counts;
}

function buildReportSummary(visibleRows) {
    const reports = new Map();

    visibleRows.forEach(row => {
        const reportId = row.dataset.reportId;

        if (!reports.has(reportId)) {
            reports.set(reportId, {
                reportId: reportId,
                reportTitle: row.dataset.reportTitle || "",
                commentCount: 0,
                overdueCount: 0,
                noReplyCount: 0,
                waitingReplyCount: 0
            });
        }

        const report = reports.get(reportId);

        report.commentCount++;

        if (row.dataset.overdue === "true") {
            report.overdueCount++;
        }

        if (row.dataset.noReply === "true") {
            report.noReplyCount++;
        }

        if (row.dataset.waitingReply === "true") {
            report.waitingReplyCount++;
        }
    });

    return Array.from(reports.values());
}
```

The right-side assistant can then show:

```text
Visible Reports: 12
Visible Comments: 48
Top Report: Report 1008 with 9 comments
Reports With Overdue Comments: 3
```

---

## 19. Paging Recommendation

Do not use GridView server-side paging in the first version if the goal is client-side filtering across all results.

Server-side GridView paging only renders the current page of rows to the browser. JavaScript cannot filter rows that were not rendered.

For a few hundred metadata rows, it is acceptable to render all rows and let JavaScript handle filtering.

If paging is later needed, implement client-side paging carefully and separate the reasons for hiding rows:

```text
hidden-by-filter
hidden-by-page
```

This prevents filter logic and paging logic from interfering with paging logic.

---

## 20. Security Notes

Client-side filtering is not a security mechanism.

If a user is not allowed to see a field, that field must not be returned from the server or rendered into HTML.

Important rules:

- The stored procedure should only return data the current management user is allowed to see.
- The dashboard should not render full comment bodies.
- Sensitive data should not be stored in `data-*` attributes.
- The detail page must perform its own permission checks.
- Do not rely on hidden columns, hidden buttons, or JavaScript filtering for security.

Recommended security wording:

```text
JavaScript can improve the reading and filtering experience, but it must not be used as an authorization layer.
```

---

## 21. Performance Notes

This approach is appropriate when:

- The page is used by a small group of internal management users.
- The dataset is only a few hundred metadata rows.
- The page does not include full comment bodies.
- The dashboard does not require real-time synchronization.
- The server does not need to re-query the database for every filter action.

This approach may need to be redesigned if:

- The dataset grows to thousands or tens of thousands of rows.
- Each row contains long text fields.
- The dashboard requires real-time updates.
- Multiple users frequently update data at the same time.
- Server-side paging, sorting, or filtering becomes necessary.

A future version could move toward:

```text
Stored Procedure with optional parameters
        ↓
Server-side filtering and paging
        ↓
JSON API
        ↓
JavaScript/DataTables.js rendering
```

---

## 22. MVP Implementation Plan

### Phase 1: Data and GridView

- Create or reuse the parameterless stored procedure.
- Return active report/comment metadata only.
- Bind the result to a GridView.
- Render one row per active comment.
- Add `data-*` attributes in `RowDataBound`.

### Phase 2: Basic Filters

- Add filter controls in the right panel.
- Implement `Search`, `Reset`, and `Refresh`.
- Implement client-side filtering using AND logic.
- Use `hidden-by-filter` instead of removing rows.

### Phase 3: Summary Panel

- Show visible comment count.
- Show visible report count.
- Show no-reply count.
- Show waiting-reply count.
- Show overdue count.
- Show oldest pending comment.

### Phase 4: Report-Level Assistant

- Group visible rows by `ReportId`.
- Show top reports by active comment count.
- Show reports with overdue comments.
- Show selected report context.

### Phase 5: Polish and Validation

- Add priority badges.
- Add row click behavior.
- Validate date filtering.
- Validate keyword search.
- Test reset and refresh behavior.
- Confirm security and permission boundaries.

---

## 23. Acceptance Criteria

The first version should satisfy these criteria:

- The page loads active report/comment metadata from the stored procedure.
- Archived or closed reports do not appear in the dashboard.
- The GridView displays one row per active comment.
- Each row includes stable `data-*` attributes.
- Filters work without postback.
- Multiple filters are evaluated together.
- Reset clears filters without reloading the page.
- Refresh reloads the latest data from the database.
- The right-side assistant updates based on currently visible rows.
- The dashboard shows both comment-level and report-level summaries.
- The dashboard can identify reports with many active comments.
- The dashboard does not expose full comment body content.
- The detail page remains responsible for real comment operations and permission checks.

---

## 24. Future Enhancements

Possible future improvements:

- Server-side filtering with stored procedure parameters.
- Server-side paging for large datasets.
- JSON API endpoint instead of direct GridView rendering.
- DataTables.js integration.
- Saved filter views.
- Export current filtered view to CSV or Excel.
- Reminder integration.
- Role-based dashboard views.
- Real-time update indicator.
- Last refreshed timestamp.
- Report-level expandable rows.
- Comment aging trend visualization.

---

## 25. AI Development Notes

When discussing this feature with an AI coding assistant, use the following instructions:

```text
We are building an ASP.NET Web Forms Comment Manager Dashboard.

The dashboard should show current active report/comment metadata only.
Archived or closed reports are excluded by the stored procedure.
The page is not a historical archive.

The stored procedure returns metadata only, not full comment bodies.
The GridView should render one row per active comment.
Each row should include stable data-* attributes added in RowDataBound.
JavaScript should handle client-side filtering, counting, report grouping, and right-side summary updates.

The right-side assistant should summarize visible rows, including:
- Active comments
- Active reports
- No-reply comments
- Waiting-reply comments
- Overdue comments
- Top reports by active comment count
- Selected row and selected report context

Do not use JavaScript for security.
Do not store full comment bodies in HTML or data-* attributes.
The report/comment detail page remains responsible for real operations and permission checks.
```

---

## 26. Final Recommendation

For the current version, the recommended solution is:

```text
Parameterless Stored Procedure
        ↓
Returns current active report/comment metadata only
        ↓
ASP.NET Web Forms GridView
        ↓
One row per active comment
        ↓
RowDataBound adds report-level and comment-level data-* metadata
        ↓
JavaScript handles local filter/search/count/report grouping
        ↓
Right-side assistant summarizes current visible comments and reports
        ↓
User opens the report/comment detail page for real operations
```

The most important design rule is:

```text
Do not treat the dashboard as a historical comment archive.
Treat it as a live snapshot of active reports that still require comment management.
```

The most important metrics are:

```text
Active Reports
Active Comments
Comments Per Report
Reports With Overdue Comments
Reports With No Reply Comments
Reports With Waiting Reply Comments
Top Reports by Active Comment Count
Oldest Pending Comment
```

This design is a practical and maintainable compromise for an existing ASP.NET Web Forms application. It avoids unnecessary server requests, preserves the stored procedure-based data source, keeps the implementation compatible with Web Forms, and provides a smoother dashboard experience for management users.


Layout 
┌──────────────────────────────────────────────┐
│ Header / Page Title / Summary Cards           │
├───────────────────────────────┬──────────────┤
│ Left Grid Area                │ Right Panel   │
│ fixed height                  │ fixed height  │
│ overflow-y: auto              │ sticky/fixed  │
│                               │               │
│ GridView rows scroll here     │ Filter        │
│                               │ Summary       │
│                               │ Selected Row  │
└───────────────────────────────┴──────────────┘

Top:
- Page title
- Active Reports
- Active Comments
- Overdue
- No Reply
- Waiting Reply

Body:
- Left fixed-height scrollable GridView
- Right fixed-height sidebar

Left:
- GridView
- sticky table header
- row highlight on click

Right:
- Filter controls
- Search / Reset / Refresh
- Current visible summary
- Top current view reports by active comment count
- Selected row detail(option)
