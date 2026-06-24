using System;

namespace CommentManager.Models
{
    public class EmployeeReportListItem
    {
        public int ReportId { get; set; }
        public string Title { get; set; }
        public string ReviewStatus { get; set; }
        public DateTime SubmittedAtUtc { get; set; }
        public DateTime? ClosedAtUtc { get; set; }
        public int UnreadReviewerCommentCount { get; set; }
    }

    public class ReviewerReportListItem
    {
        public int ReportId { get; set; }
        public string Title { get; set; }
        public string SubmitterName { get; set; }
        public string ReviewStatus { get; set; }
        public DateTime SubmittedAtUtc { get; set; }
        public DateTime? ClosedAtUtc { get; set; }
        public int UnreadEmployeeReplyCount { get; set; }
    }
}