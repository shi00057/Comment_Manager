using System;

namespace CommentManager.Models
{
    public class EmployeeReply
    {
        public int EmployeeReplyId { get; set; }
        public int ReviewerCommentId { get; set; }
        public int ReportId { get; set; }
        public int EmployeeUserId { get; set; }
        public string EmployeeName { get; set; }
        public string ReplyText { get; set; }
        public bool IsUnreadByReviewer { get; set; }
        public DateTime CreatedAtUtc { get; set; }
    }
}