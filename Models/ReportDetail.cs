using System;

namespace CommentManager.Models
{
    public class ReportDetail
    {
        public int ReportId { get; set; }
        public int SubmitterUserId { get; set; }
        public string SubmitterName { get; set; }
        public string Title { get; set; }
        public string ReportBody { get; set; }
        public string ReviewStatus { get; set; }
        public DateTime SubmittedAtUtc { get; set; }
        public DateTime? ClosedAtUtc { get; set; }
        public int? ClosedByUserId { get; set; }

        public bool IsClosed
        {
            get { return string.Equals(ReviewStatus, "Closed", StringComparison.OrdinalIgnoreCase); }
        }
    }
}