using System;
using CommentManager;

public partial class Reports : System.Web.UI.Page
{
    private readonly ReportRepository _reportRepository = new ReportRepository();

    protected void Page_Load(object sender, EventArgs e)
    {
        if (!EnsureLoggedIn())
        {
            return;
        }

        if (!IsPostBack)
        {
            BindReports();
        }
    }

    private void BindReports()
    {
        int userId = (int)Session["UserId"];
        string roleName = Session["RoleName"].ToString();
        string filter = Request.QueryString["filter"] ?? string.Empty;

        FilterLiteral.Text = Server.HtmlEncode(BuildFilterLabel(roleName, filter));

        try
        {
            ReportsGrid.DataSource = _reportRepository.GetReportsForUser(userId, roleName, filter);
            ReportsGrid.DataBind();
        }
        catch (Exception ex)
        {
            ShowError("Unable to load reports. " + Server.HtmlEncode(ex.Message));
        }
    }

    private static string BuildFilterLabel(string roleName, string filter)
    {
        if (string.Equals(roleName, "Employee", StringComparison.OrdinalIgnoreCase) && string.Equals(filter, "pending-reply", StringComparison.OrdinalIgnoreCase))
        {
            return "Showing reports with reviewer comments waiting for employee reply.";
        }

        if (string.Equals(roleName, "Reviewer", StringComparison.OrdinalIgnoreCase) && string.Equals(filter, "overdue", StringComparison.OrdinalIgnoreCase))
        {
            return "Showing reports with comments overdue by more than 5 days.";
        }

        return "Showing reports for the logged-in demo user.";
    }

    private bool EnsureLoggedIn()
    {
        if (Session["UserId"] == null || Session["RoleName"] == null)
        {
            Response.Redirect("~/Login.aspx", false);
            return false;
        }

        return true;
    }

    private void ShowError(string message)
    {
        MessagePanel.Visible = true;
        MessageLiteral.Text = message;
    }
}