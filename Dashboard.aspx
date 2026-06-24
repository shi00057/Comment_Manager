<%@ Page Title="Dashboard" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Dashboard.aspx.cs" Inherits="Dashboard" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <section class="page-header">
        <div>
            <h1>Dashboard</h1>
            <p class="muted"><asp:Literal ID="UserLiteral" runat="server" /></p>
        </div>
        <asp:HyperLink ID="SwitchUserLink" CssClass="button secondary" NavigateUrl="~/Login.aspx" Text="Switch user" runat="server" />
    </section>
    <asp:Panel ID="MessagePanel" CssClass="message error" Visible="false" runat="server">
        <asp:Literal ID="MessageLiteral" runat="server" />
    </asp:Panel>
    <asp:Panel ID="EmployeePanel" Visible="false" runat="server">
        <section class="stats">
            <div class="stat"><strong><asp:Literal ID="EmployeeUnreadLiteral" runat="server" /></strong><span>Unread reviewer comments</span></div>
            <div class="stat"><strong><asp:Literal ID="EmployeePendingLiteral" runat="server" /></strong><span>Reviewer comments waiting for reply</span></div>
            <a class="stat" href="Reports.aspx?filter=pending-reply"><strong>Open</strong><span>Reports filtered by pending reply</span></a>
        </section>
    </asp:Panel>
    <asp:Panel ID="ReviewerPanel" Visible="false" runat="server">
        <section class="stats">
            <div class="stat"><strong><asp:Literal ID="ReviewerUnreadLiteral" runat="server" /></strong><span>Unread employee replies</span></div>
            <div class="stat"><strong><asp:Literal ID="ReviewerWaitingLiteral" runat="server" /></strong><span>Comments waiting for reply</span></div>
            <div class="stat"><strong><asp:Literal ID="ReviewerOverdueLiteral" runat="server" /></strong><span>Comments overdue by more than 5 days</span></div>
            <a class="stat" href="Reports.aspx?filter=overdue"><strong>Open</strong><span>Reports filtered by overdue comments</span></a>
        </section>
    </asp:Panel>
</asp:Content>