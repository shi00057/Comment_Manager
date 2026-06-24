using System;

namespace CommentManager.Models
{
    public class ReminderCandidate
    {
        public int ReviewerCommentId { get; set; }
        public int ReportId { get; set; }
        public string Title { get; set; }
        public string SubmitterName { get; set; }
        public string CommentText { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public DateTime? LastReminderAtUtc { get; set; }
        public int ReminderCount { get; set; }
    }
}