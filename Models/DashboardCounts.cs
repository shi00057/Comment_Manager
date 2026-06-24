namespace CommentManager.Models
{
    public class EmployeeDashboardCounts
    {
        public int OpenReportCount { get; set; }
        public int UnreadReviewerCommentCount { get; set; }
    }

    public class ReviewerDashboardCounts
    {
        public int AssignedOpenReportCount { get; set; }
        public int UnreadEmployeeReplyCount { get; set; }
        public int ReminderCandidateCount { get; set; }
    }
}