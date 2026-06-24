using System;
using System.Web.UI.WebControls;
using CommentManager;

public partial class Login : System.Web.UI.Page
{
    private readonly UserRepository _userRepository = new UserRepository();

    protected void Page_Load(object sender, EventArgs e)
    {
        if (!IsPostBack)
        {
            BindUsers();
        }
    }

    protected void LoginButton_Click(object sender, EventArgs e)
    {
        int userId;
        if (!int.TryParse(UserDropDown.SelectedValue, out userId))
        {
            ShowError("Choose a valid demo user.");
            return;
        }

        DemoUser user = _userRepository.GetUserById(userId);
        if (user == null)
        {
            ShowError("The selected user is no longer available.");
            return;
        }

        Session["UserId"] = user.UserId;
        Session["RoleName"] = user.RoleName;
        Session["UserName"] = user.UserName;
        Response.Redirect("~/Dashboard.aspx", false);
    }

    private void BindUsers()
    {
        try
        {
            UserDropDown.DataSource = _userRepository.GetActiveUsers();
            UserDropDown.DataTextField = "UserName";
            UserDropDown.DataValueField = "UserId";
            UserDropDown.DataBind();
        }
        catch (Exception ex)
        {
            ShowError("Unable to load demo users. Run the database scripts and check Web.config. " + Server.HtmlEncode(ex.Message));
        }
    }

    private void ShowError(string message)
    {
        MessagePanel.Visible = true;
        MessageLiteral.Text = message;
    }
}