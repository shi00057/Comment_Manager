using System;

namespace CommentManager.Models
{
    public class ReviewerComment
    {
        public int ReviewerCommentId { get; set; }
        public int ReportId { get; set; }
        public int ReviewerUserId { get; set; }
        public string ReviewerName { get; set; }
        public string CommentText { get; set; }
        public bool IsUnreadByEmployee { get; set; }
        public bool HasEmployeeReply { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public DateTime? LastReminderAtUtc { get; set; }
        public int ReminderCount { get; set; }
    }
}