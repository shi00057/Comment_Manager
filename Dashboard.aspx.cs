using System;
using CommentManager;

public partial class Dashboard : System.Web.UI.Page
{
    private readonly NotificationRepository _notificationRepository = new NotificationRepository();

    protected void Page_Load(object sender, EventArgs e)
    {
        if (!EnsureLoggedIn())
        {
            return;
        }

        if (!IsPostBack)
        {
            BindDashboard();
        }
    }

    private void BindDashboard()
    {
        int userId = (int)Session["UserId"];
        string roleName = Session["RoleName"].ToString();
        UserLiteral.Text = Server.HtmlEncode(Session["UserName"] + " - " + roleName);

        try
        {
            if (string.Equals(roleName, "Employee", StringComparison.OrdinalIgnoreCase))
            {
                EmployeeNotificationCounts counts = _notificationRepository.GetEmployeeCounts(userId);
                EmployeeUnreadLiteral.Text = counts.UnreadReviewerCommentCount.ToString();
                EmployeePendingLiteral.Text = counts.WaitingForEmployeeReplyCount.ToString();
                EmployeePanel.Visible = true;
                ReviewerPanel.Visible = false;
                return;
            }

            if (string.Equals(roleName, "Reviewer", StringComparison.OrdinalIgnoreCase))
            {
                ReviewerNotificationCounts counts = _notificationRepository.GetReviewerCounts(userId);
                ReviewerUnreadLiteral.Text = counts.UnreadEmployeeReplyCount.ToString();
                ReviewerWaitingLiteral.Text = counts.WaitingForReplyCount.ToString();
                ReviewerOverdueLiteral.Text = counts.OverdueCommentCount.ToString();
                ReviewerPanel.Visible = true;
                EmployeePanel.Visible = false;
                return;
            }

            ShowError("This demo dashboard supports Employee and Reviewer roles.");
        }
        catch (Exception ex)
        {
            ShowError("Unable to load dashboard counts. " + Server.HtmlEncode(ex.Message));
        }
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