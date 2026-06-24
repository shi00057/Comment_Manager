using System.Collections.Generic;

namespace CommentManager.Models
{
    public class ReportThread
    {
        public ReportThread()
        {
            ReviewerComments = new List<ReviewerComment>();
            EmployeeReplies = new List<EmployeeReply>();
        }

        public IList<ReviewerComment> ReviewerComments { get; private set; }
        public IList<EmployeeReply> EmployeeReplies { get; private set; }
    }
}