using System.Web.Routing;

namespace CommentManager.App_Start
{
    public static class RouteConfig
    {
        public static void RegisterRoutes(RouteCollection routes)
        {
            routes.MapPageRoute("EmployeeReports", "employee/reports", "~/Employee/Reports.aspx");
            routes.MapPageRoute("ReviewerDashboard", "reviewer/dashboard", "~/Reviewer/Dashboard.aspx");
        }
    }
}