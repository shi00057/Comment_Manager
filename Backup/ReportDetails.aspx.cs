using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.UI.WebControls;
using CommentManager;

public partial class ReportDetails : System.Web.UI.Page
{
    private readonly ReportRepository _reportRepository = new ReportRepository();
    private readonly CommentRepository _commentRepository = new CommentRepository();

    private int CurrentUserId
    {
        get { return (int)Session["UserId"]; }
    }

    private string CurrentRoleName
    {
        get { return Session["RoleName"].ToString(); }
    }

    private int ReportId
    {
        get { return (int)ViewState["ReportId"]; }
        set { ViewState["ReportId"] = value; }
    }

    private ReportInfo _currentReport;

    protected void Page_Load(object sender, EventArgs e)
    {
        if (!EnsureLoggedIn())
        {
            return;
        }

        int reportId;
        if (!int.TryParse(Request.QueryString["ReportId"], out reportId) || reportId <= 0)
        {
            ShowError("A valid ReportId query string value is required.");
            DisablePageActions();
            return;
        }

        ReportId = reportId;

        if (!IsPostBack)
        {
            BindPage();
        }
    }

    protected void AddCommentButton_Click(object sender, EventArgs e)
    {
        if (!RequireRole("Reviewer"))
        {
            return;
        }

        ReportInfo report = _reportRepository.GetReportById(ReportId);
        if (!CanReviewerAccess(report))
        {
            ShowError("You are not allowed to add a comment to this report.");
            return;
        }

        if (report.IsClosed)
        {
            ShowError("This report is closed.");
            return;
        }

        string commentText = ReviewerCommentTextBox.Text.Trim();
        if (commentText.Length == 0)
        {
            ShowError("Enter a reviewer comment.");
            return;
        }

        try
        {
            _commentRepository.AddReviewerComment(ReportId, CurrentUserId, commentText);
            ReviewerCommentTextBox.Text = string.Empty;
            ShowSuccess("Reviewer comment added.");
            BindPage();
        }
        catch (Exception ex)
        {
            ShowError("Unable to add reviewer comment. " + Server.HtmlEncode(ex.Message));
        }
    }

    protected void CloseReportButton_Click(object sender, EventArgs e)
    {
        if (!RequireRole("Reviewer"))
        {
            return;
        }

        ReportInfo report = _reportRepository.GetReportById(ReportId);
        if (!CanReviewerAccess(report))
        {
            ShowError("You are not allowed to close this report.");
            return;
        }

        try
        {
            _reportRepository.CloseReportReview(ReportId, CurrentUserId);
            ShowSuccess("Report review closed.");
            BindPage();
        }
        catch (Exception ex)
        {
            ShowError("Unable to close report. " + Server.HtmlEncode(ex.Message));
        }
    }

    protected void CommentsRepeater_ItemCommand(object source, RepeaterCommandEventArgs e)
    {
        int reviewerCommentId;
        if (!int.TryParse(e.CommandArgument.ToString(), out reviewerCommentId) || reviewerCommentId <= 0)
        {
            ShowError("Invalid comment id.");
            return;
        }

        ReportInfo report = _reportRepository.GetReportById(ReportId);
        if (report == null || report.IsClosed)
        {
            ShowError("This report is closed or unavailable.");
            return;
        }

        if (string.Equals(e.CommandName, "Reply", StringComparison.OrdinalIgnoreCase))
        {
            if (!CanEmployeeAccess(report))
            {
                ShowError("You are not allowed to reply to this report.");
                return;
            }

            TextBox replyTextBox = (TextBox)e.Item.FindControl("ReplyTextBox");
            string replyText = replyTextBox == null ? string.Empty : replyTextBox.Text.Trim();
            if (replyText.Length == 0)
            {
                ShowError("Enter a reply.");
                return;
            }

            try
            {
                _commentRepository.AddEmployeeReply(reviewerCommentId, CurrentUserId, replyText);
                ShowSuccess("Reply added.");
                BindPage();
            }
            catch (Exception ex)
            {
                ShowError("Unable to add reply. " + Server.HtmlEncode(ex.Message));
            }
        }

        if (string.Equals(e.CommandName, "Reminder", StringComparison.OrdinalIgnoreCase))
        {
            if (!CanReviewerAccess(report))
            {
                ShowError("You are not allowed to send reminders for this report.");
                return;
            }

            TextBox reminderTextBox = (TextBox)e.Item.FindControl("ReminderTextBox");
            string reminderText = reminderTextBox == null ? string.Empty : reminderTextBox.Text.Trim();

            try
            {
                _commentRepository.SendReminder(reviewerCommentId, CurrentUserId, reminderText);
                ShowSuccess("Reminder sent.");
                BindPage();
            }
            catch (Exception ex)
            {
                ShowError("Unable to send reminder. " + Server.HtmlEncode(ex.Message));
            }
        }
    }

    protected void CommentsRepeater_ItemDataBound(object sender, RepeaterItemEventArgs e)
    {
        if (e.Item.ItemType != ListItemType.Item && e.Item.ItemType != ListItemType.AlternatingItem)
        {
            return;
        }

        ReviewerCommentItem comment = (ReviewerCommentItem)e.Item.DataItem;
        Repeater repliesRepeater = (Repeater)e.Item.FindControl("RepliesRepeater");
        if (repliesRepeater != null)
        {
            repliesRepeater.DataSource = comment.Replies;
            repliesRepeater.DataBind();
        }

        bool isClosed = _currentReport != null && _currentReport.IsClosed;
        Panel employeeReplyPanel = (Panel)e.Item.FindControl("EmployeeReplyPanel");
        Panel reminderPanel = (Panel)e.Item.FindControl("ReminderPanel");

        if (employeeReplyPanel != null)
        {
            employeeReplyPanel.Visible = !isClosed
                && string.Equals(CurrentRoleName, "Employee", StringComparison.OrdinalIgnoreCase)
                && !comment.HasEmployeeReply;
        }

        if (reminderPanel != null)
        {
            reminderPanel.Visible = !isClosed
                && string.Equals(CurrentRoleName, "Reviewer", StringComparison.OrdinalIgnoreCase)
                && comment.IsOverdue;
        }
    }

    private void BindPage()
    {
        try
        {
            ReportInfo report = _reportRepository.GetReportById(ReportId);
            if (report == null)
            {
                ShowError("Report not found.");
                DisablePageActions();
                return;
            }

            if (!CanEmployeeAccess(report) && !CanReviewerAccess(report))
            {
                ShowError("You are not allowed to view this report.");
                DisablePageActions();
                return;
            }

            _currentReport = report;
            IList<ReviewerCommentItem> comments = _commentRepository.GetReportThread(ReportId, CurrentUserId);

            TitleLiteral.Text = Server.HtmlEncode(report.Title);
            MetaLiteral.Text = Server.HtmlEncode("Report #" + report.ReportId + " submitted by " + report.SubmitterName + " on " + report.SubmittedAtUtc.ToString("yyyy-MM-dd HH:mm") + " UTC");
            StatusLiteral.Text = "<span class='badge " + (report.IsClosed ? "closed" : string.Empty) + "'>" + Server.HtmlEncode(report.ReviewStatus) + "</span>";
            BodyLiteral.Text = Server.HtmlEncode(report.ReportBody).Replace("\r\n", "<br />").Replace("\n", "<br />");

            CommentsRepeater.DataSource = comments;
            CommentsRepeater.DataBind();

            bool isReviewer = string.Equals(CurrentRoleName, "Reviewer", StringComparison.OrdinalIgnoreCase);
            ReviewerActionsPanel.Visible = isReviewer && !report.IsClosed;
            CloseReportButton.Visible = isReviewer && !report.IsClosed;
            ClosedPanel.Visible = report.IsClosed;
        }
        catch (Exception ex)
        {
            ShowError("Unable to load report details. " + Server.HtmlEncode(ex.Message));
            DisablePageActions();
        }
    }

    private bool CanEmployeeAccess(ReportInfo report)
    {
        return report != null
            && string.Equals(CurrentRoleName, "Employee", StringComparison.OrdinalIgnoreCase)
            && report.SubmitterUserId == CurrentUserId;
    }

    private bool CanReviewerAccess(ReportInfo report)
    {
        return report != null
            && string.Equals(CurrentRoleName, "Reviewer", StringComparison.OrdinalIgnoreCase)
            && _reportRepository.IsReviewerAssigned(report.ReportId, CurrentUserId);
    }

    private bool RequireRole(string roleName)
    {
        if (!string.Equals(CurrentRoleName, roleName, StringComparison.OrdinalIgnoreCase))
        {
            ShowError("This action is not allowed for your role.");
            return false;
        }

        return true;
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

    private void DisablePageActions()
    {
        ReviewerActionsPanel.Visible = false;
        ClosedPanel.Visible = false;
        CommentsRepeater.Visible = false;
    }

    private void ShowError(string message)
    {
        MessagePanel.Visible = true;
        MessagePanel.CssClass = "message error";
        MessageLiteral.Text = message;
    }

    private void ShowSuccess(string message)
    {
        MessagePanel.Visible = true;
        MessagePanel.CssClass = "message success";
        MessageLiteral.Text = message;
    }
}