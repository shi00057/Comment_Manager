# Design Plan II  
## Crystal Reports HTML Dashboard Integration for ASP.NET Web Forms (.NET Framework 4.8)

## 1. Purpose

This design describes how to display a Crystal Reports report inside an ASP.NET Web Forms application using a dashboard-style layout.

The Crystal Reports API is responsible for:

- Connecting to the database
- Executing the report
- Rendering the report
- Exporting the report as HTML
- Returning the generated HTML as a byte array
- Exporting the same report as PDF through a separate API endpoint

The Web Forms application is responsible for:

- Displaying the returned Crystal HTML
- Providing report navigation controls
- Calling the PDF export API
- Scanning the displayed report for fixed status keywords
- Showing summary statistics beside the report
- Preserving the existing Bootstrap visual style used by the application

The final user interface will use a responsive two-column layout:

- **Left side:** Crystal Report viewer area and report controls
- **Right side:** Report summary and non-compliant section list

---

## 2. Background

The current report API returns only one value:

```text
HTML byte array
```

The API does not return structured report data or summary JSON.

All SQL execution, database connections, stored procedure calls, formulas, grouping, and report formatting are handled internally by Crystal Reports.

Because the application layer receives only the generated HTML, the HTML document becomes the only available source for both:

1. Visual report display
2. Client-side report analysis

This design avoids duplicating the Crystal Report database queries in the Web Forms application.

---

## 3. High-Level Architecture

```mermaid
flowchart LR
    U[User Browser] --> W[ASP.NET Web Forms Page]
    W --> P[Same-Origin HTML Proxy]
    P --> A[Crystal Reports API]
    A --> D[(Database)]
    A --> C[Crystal Report Engine]
    C --> H[HTML Byte Array]
    H --> P
    P --> I[Report iframe]

    W --> S[JavaScript Report Scanner]
    I --> S
    S --> R[Summary Panel]

    W --> B[PDF Export Button]
    B --> PA[Crystal PDF API]
    PA --> D
    PA --> C
    C --> PDF[PDF Download]
```

---

## 4. Proposed User Interface

The page will use Bootstrap and will be divided into two responsive columns.

### Desktop layout

```text
+------------------------------------------------+----------------------+
| Report toolbar                                 | Report Summary       |
| Previous | Page 1 of 3 | Next | Export PDF    |                      |
+------------------------------------------------+ Meets Standard: 8   |
|                                                | Not Meet: 3          |
|                                                |                      |
|              Crystal Report HTML               | Sections Not Meeting |
|                                                | Standard:            |
|                                                | - Documentation      |
|                                                | - Equipment          |
|                                                | - Infection Control  |
+------------------------------------------------+----------------------+
```

### Mobile or narrow-screen layout

The two columns will automatically become a vertical layout:

```text
Report Viewer
Report Summary
```

A suggested Bootstrap structure is:

```html
<div class="container-fluid">
    <div class="row g-3">

        <div class="col-12 col-xl-8">
            <div class="card shadow-sm">
                <div class="card-header">
                    Report controls
                </div>

                <div class="card-body p-0">
                    <iframe id="reportFrame"
                            class="report-frame"
                            sandbox="allow-same-origin">
                    </iframe>
                </div>
            </div>
        </div>

        <div class="col-12 col-xl-4">
            <div class="card shadow-sm position-sticky"
                 style="top: 1rem;">
                <div class="card-header">
                    Report Summary
                </div>

                <div class="card-body">
                    Summary content
                </div>
            </div>
        </div>

    </div>
</div>
```

---

## 5. Report Loading Strategy

The Web Forms page should not directly expose the remote Crystal Reports API URL inside the iframe.

Instead, the iframe should load the report through a same-origin proxy endpoint in the Web Forms application.

Example:

```html
<iframe id="reportFrame"
        src="/ReportHtmlProxy.ashx?requestId=12345"
        sandbox="allow-same-origin">
</iframe>
```

The proxy will:

1. Validate the user and report request
2. Call the Crystal Reports API
3. Receive the HTML byte array
4. Set the correct response content type
5. Write the HTML bytes directly to the response

Example proxy response logic:

```csharp
context.Response.Clear();
context.Response.ContentType = "text/html; charset=utf-8";
context.Response.BinaryWrite(htmlByteArray);
context.Response.End();
```

### Reason for using a same-origin proxy

The parent Web Forms page must be able to inspect the iframe document with JavaScript.

For example:

```javascript
const reportDocument =
    document.getElementById("reportFrame").contentDocument;
```

This is only allowed when the iframe document and the parent page are considered same-origin.

The proxy also allows the Web Forms application to keep API credentials, security logic, and internal URLs on the server side.

---

## 6. Crystal HTML Pagination

### 6.1 Important distinction

A Crystal Report may be three or four pages when exported as PDF, but that does not automatically mean the exported HTML contains interactive browser pagination.

Crystal Reports may generate:

- One HTML document containing all report pages
- Page-sized HTML containers
- HTML page-break styles
- One continuous HTML document without reliable page boundaries

Therefore, the application must inspect the generated HTML before deciding which pagination mode to use.

---

## 7. Pagination Modes

### 7.1 Mode A: Stable page containers are available

This is the preferred mode.

Example generated structure:

```html
<div class="cr-page">Page 1 content</div>
<div class="cr-page">Page 2 content</div>
<div class="cr-page">Page 3 content</div>
```

The application can show only one page container at a time:

```javascript
function showPage(pageIndex) {
    const pages = getReportPages();

    pages.forEach(function (page, index) {
        page.style.display =
            index === pageIndex ? "block" : "none";
    });

    updatePageIndicator(pageIndex + 1, pages.length);
}
```

Supported controls:

- First page
- Previous page
- Next page
- Last page
- Page number selection
- Current page indicator

---

### 7.2 Mode B: Page-break markers are available

The HTML may contain elements using styles such as:

```css
page-break-after: always;
break-after: page;
page-break-before: always;
break-before: page;
```

The application can search for these markers and group the surrounding nodes into page containers.

Diagnostic example:

```javascript
function findPageBreakElements(doc) {
    const reportWindow = doc.defaultView;

    return Array.from(doc.body.querySelectorAll("*"))
        .filter(function (element) {
            const style =
                reportWindow.getComputedStyle(element);

            return style.breakAfter === "page"
                || style.breakBefore === "page"
                || style.pageBreakAfter === "always"
                || style.pageBreakBefore === "always";
        });
}
```

This mode requires testing against the actual Crystal-generated HTML structure.

---

### 7.3 Mode C: No reliable page boundaries are available

If the HTML does not contain stable page containers or page-break markers, the report should use continuous scrolling.

The application should not divide the report by fixed pixel height.

For example, this approach should be avoided:

```javascript
const pageHeight = 1000;
```

Fixed-height pagination may split:

- A report section
- A row
- A paragraph
- A table
- A status result

In this mode:

- The report is displayed continuously
- Previous and next buttons are hidden or disabled
- The interface may show `Continuous View`
- The summary panel can still navigate to individual report sections

---

## 8. Division of Responsibilities

### 8.1 ASP.NET Web Forms code-behind responsibilities

The C# code-behind or handler should manage:

- Authentication
- Authorization
- Request validation
- Report identifier validation
- API communication
- Proxy response generation
- PDF export request creation
- Error handling
- Logging
- Optional report caching
- Download auditing

### 8.2 JavaScript responsibilities

JavaScript should manage:

- Detecting report pages
- Previous-page navigation
- Next-page navigation
- Page number selection
- Updating page indicators
- Scanning report content
- Counting report statuses
- Locating non-compliant sections
- Navigating from the summary panel to the report
- Highlighting selected sections

Using JavaScript for page navigation avoids unnecessary Web Forms postbacks and prevents the iframe from being reloaded after every page change.

---

## 9. Report Summary Requirements

The right-side panel will show:

- Total sections meeting the standard
- Total sections not meeting the standard
- Optional unknown or unrecognized status count
- Names of all sections not meeting the standard
- Optional page number for each non-compliant section
- A clickable link from each result to its report location

Example:

```text
Report Summary

Meets Standard: 8
Not Meet: 3
Unknown: 0

Sections Not Meeting Standard

1. Documentation
2. Equipment
3. Infection Control
```

---

## 10. HTML Scanning Strategy

The application should not count keywords across the entire raw HTML document without section boundaries.

A simple search such as the following is not reliable:

```javascript
html.match(/meet/gi);
```

Potential problems include:

- `Not Meet` also contains the word `Meet`
- Report headers may repeat on every page
- A legend may contain the same status text
- Hidden text may be counted
- Crystal may divide one phrase across multiple HTML elements
- Duplicate section labels may appear in headers or footers

The correct strategy is:

1. Identify each report section
2. Read only the content associated with that section
3. Determine the section status
4. Count each section once
5. Store the section title, status, page index, and DOM location

Suggested JavaScript result structure:

```javascript
[
    {
        sectionName: "Documentation",
        status: "NOT_MEET",
        pageIndex: 1,
        element: sectionElement
    },
    {
        sectionName: "Equipment",
        status: "MEETS_STANDARD",
        pageIndex: 2,
        element: sectionElement
    }
]
```

---

## 11. Status Normalization

The status text should be normalized before comparison.

Example:

```javascript
function normalizeText(value) {
    return value
        .replace(/\s+/g, " ")
        .trim()
        .toUpperCase();
}
```

Negative statuses must be checked before positive statuses.

Example:

```javascript
function determineStatus(text) {
    const normalized = normalizeText(text);

    if (normalized.includes("DOES NOT MEET STANDARD")
        || normalized.includes("NOT MEET")) {
        return "NOT_MEET";
    }

    if (normalized.includes("MEETS STANDARD")) {
        return "MEETS_STANDARD";
    }

    return "UNKNOWN";
}
```

This prevents `NOT MEET` from being incorrectly counted as `MEET`.

---

## 12. Recommended Machine-Readable Markers

Parsing visual HTML is possible, but it is more reliable if the Crystal Report includes fixed machine-readable markers.

A Crystal formula field could output text such as:

```text
[[CRSTAT|SECTION=Documentation|STATUS=NOT_MEET]]
```

or:

```text
[[CRSTAT|SECTION=Equipment|STATUS=MEETS_STANDARD]]
```

JavaScript can then scan specifically for these markers instead of depending on fonts, colors, table positions, or Crystal-generated CSS class names.

Example pattern:

```javascript
const markerPattern =
    /\[\[CRSTAT\|SECTION=(.*?)\|STATUS=(.*?)\]\]/g;
```

The markers may be placed in a dedicated report area and hidden by JavaScript after the iframe finishes loading.

The report template must be tested to ensure the markers remain present in the exported HTML.

---

## 13. Summary-to-Report Navigation

Each non-compliant section in the summary panel should be clickable.

When the user selects a section, the application should:

1. Determine the section page
2. Display the correct report page when pagination is enabled
3. Scroll the section into view
4. Temporarily highlight the selected section

Example:

```javascript
function navigateToFinding(finding) {
    if (finding.pageIndex !== null
        && paginationEnabled) {
        showPage(finding.pageIndex);
    }

    finding.element.scrollIntoView({
        behavior: "smooth",
        block: "center"
    });

    finding.element.classList.add(
        "report-highlight"
    );

    window.setTimeout(function () {
        finding.element.classList.remove(
            "report-highlight"
        );
    }, 2000);
}
```

Suggested CSS:

```css
.report-highlight {
    outline: 3px solid #ffc107;
    background-color: rgba(255, 193, 7, 0.2);
}
```

---

## 14. PDF Export

The PDF button will call the existing PDF export API.

The PDF will be generated again by Crystal Reports rather than printing or converting the displayed HTML.

Workflow:

```text
User clicks Export PDF
        |
        v
Web Forms validates the request
        |
        v
Application calls Crystal PDF API
        |
        v
Crystal Reports executes the report
        |
        v
PDF is returned to the user
```

This is the preferred approach because:

- Crystal Reports controls the official PDF formatting
- HTML-to-PDF conversion is not required
- Page breaks remain consistent with the report template
- Backgrounds, headers, footers, and formulas use Crystal's rendering engine

### Data consistency consideration

The HTML and PDF are generated through separate API calls.

If the database changes between the two calls, the displayed HTML and downloaded PDF may contain different data.

Possible future improvements include:

- Report request IDs
- Short-term report caching
- Snapshot identifiers
- Caching the generated PDF
- Reusing the same report data source result

For the initial implementation, regenerating the report is acceptable if exact snapshot consistency is not a business requirement.

---

## 15. Crystal HTML Resource Validation

Even if the API returns one HTML byte array, the generated HTML may reference external resources.

The implementation must check for:

```html
<img src="...">
```

```css
background-image: url(...);
```

Potential external resources include:

- Report images
- Background images
- Logos
- Chart images
- Dynamically generated image files

If external resources are present, possible solutions include:

1. Expose the resources through the same proxy
2. Rewrite relative URLs
3. Replace resource URLs with accessible absolute URLs
4. Embed images as Base64 data URIs

Example:

```html
<img src="data:image/png;base64,...">
```

This validation is especially important when the Crystal Report uses a background image.

---

## 16. iframe Security

Recommended iframe configuration:

```html
<iframe id="reportFrame"
        sandbox="allow-same-origin"
        class="report-frame">
</iframe>
```

The report HTML is expected to be static.

The iframe should not allow scripts unless the report explicitly requires them.

The parent Web Forms page will provide all navigation and analysis logic.

Additional security controls should include:

- Validating the report request
- Avoiding direct internal API exposure
- Not accepting arbitrary report file paths
- Not accepting arbitrary database credentials
- Encoding output written outside the iframe
- Applying authorization before returning report content
- Logging report access when required

---

## 17. Suggested CSS

```css
.report-frame {
    width: 100%;
    height: 78vh;
    border: 0;
    background-color: #e9ecef;
}

.report-toolbar {
    display: flex;
    flex-wrap: wrap;
    align-items: center;
    gap: 0.5rem;
}

.report-summary-list {
    max-height: 60vh;
    overflow-y: auto;
}

.report-highlight {
    outline: 3px solid #ffc107;
    background-color: rgba(255, 193, 7, 0.2);
}
```

---

## 18. Error Handling

The page should provide clear messages for the following conditions:

- Crystal Reports API is unavailable
- Report generation fails
- The API returns an empty byte array
- The HTML cannot be loaded
- The iframe document cannot be accessed
- The report structure cannot be recognized
- Pagination markers cannot be found
- Summary markers cannot be found
- PDF generation fails
- The user is not authorized to view the report

Recommended fallback behavior:

- If pagination detection fails, use continuous scrolling
- If summary parsing fails, continue showing the report
- If PDF export fails, keep the HTML report available
- Log technical details on the server
- Show a user-friendly message in the interface

---

## 19. Performance Considerations

The expected report size is approximately three to four pages.

The generated HTML byte array is expected to be relatively small, so client-side scanning is acceptable for the initial implementation.

Recommended performance practices:

- Load the report only once
- Run summary scanning only after the iframe load event
- Avoid Web Forms postbacks for page navigation
- Cache parsed section results in JavaScript
- Avoid scanning the entire iframe repeatedly
- Disable buttons while the report is loading
- Consider short-term server caching for repeated report access
- Generate the PDF only when requested

---

## 20. Implementation Phases

### Phase 1: Report display

- Create the Bootstrap two-column page
- Create the same-origin HTML proxy
- Load Crystal HTML into the iframe
- Confirm text, images, colors, and report formatting
- Add loading and error states

### Phase 2: HTML structure analysis

- Inspect the generated HTML
- Identify page containers or page-break markers
- Identify section title patterns
- Identify status text patterns
- Confirm whether text is split across multiple HTML elements

### Phase 3: Navigation

- Implement page detection
- Implement previous and next controls
- Implement page number selection
- Add continuous-view fallback
- Add current-page display

### Phase 4: Summary panel

- Parse report sections
- Normalize status text
- Count compliant and non-compliant sections
- Display the non-compliant section list
- Add summary-to-report navigation
- Add temporary section highlighting

### Phase 5: PDF export

- Connect the PDF button to the existing API
- Validate authorization and parameters
- Return the PDF with the correct filename and content type
- Add download error handling

### Phase 6: Hardening

- Test different report sizes
- Test reports with no non-compliant sections
- Test reports with all sections non-compliant
- Test reports containing repeated headers
- Test reports with background images
- Test browser compatibility
- Add logging
- Add optional caching

---

## 21. Acceptance Criteria

The implementation will be considered complete when:

1. The Web Forms page displays the Crystal-generated HTML report.
2. The page uses the application's existing Bootstrap styling.
3. The report and summary appear in a responsive left-right layout.
4. The iframe is loaded through a same-origin application endpoint.
5. The user can export the report through the independent PDF API.
6. The system detects report page boundaries when reliable markers exist.
7. The user can move between report pages without a full postback.
8. The application uses continuous scrolling when reliable pagination is unavailable.
9. The summary panel shows the correct compliant and non-compliant counts.
10. The summary panel lists each non-compliant section.
11. Clicking a non-compliant section navigates to its report location.
12. Failure of the summary parser does not prevent the report from being viewed.
13. Failure of pagination detection falls back safely to continuous view.
14. External report images and backgrounds display correctly.
15. Unauthorized users cannot retrieve report HTML or PDF content.

---

## 22. Final Design Decision

The proposed design is feasible and appropriate for the current system.

The selected approach is:

- Use Crystal Reports as the only database query and report-rendering engine
- Return the generated report as HTML bytes
- Pass the HTML through a same-origin Web Forms proxy
- Display the report inside an iframe
- Use JavaScript for pagination and report analysis
- Use Bootstrap for the dashboard layout
- Use the existing Crystal PDF API for official PDF export
- Use continuous scrolling when HTML page boundaries are not reliable
- Parse the report by section rather than counting raw keywords
- Introduce machine-readable report markers when the Crystal template can be modified

The most important next step is to inspect a real generated Crystal HTML document and identify:

- The page structure
- Page-break elements
- Section title structure
- Status text structure
- Image and background resource references

The actual HTML structure will determine the final pagination selector and section parsing implementation.
