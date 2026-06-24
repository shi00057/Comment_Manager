<%@ Page Title="Demo Login" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Login.aspx.cs" Inherits="Login" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <section class="page-header">
        <div>
            <h1>Demo login</h1>
            <p class="muted">Choose a seeded demo user. No passwords are used in this demo.</p>
        </div>
    </section>
    <asp:Panel ID="MessagePanel" CssClass="message error" Visible="false" runat="server">
        <asp:Literal ID="MessageLiteral" runat="server" />
    </asp:Panel>
    <section class="panel">
        <div class="form-row">
            <label for="<%= UserDropDown.ClientID %>">User</label>
            <asp:DropDownList ID="UserDropDown" runat="server" />
        </div>
        <asp:Button ID="LoginButton" runat="server" Text="Continue" OnClick="LoginButton_Click" />
    </section>
</asp:Content>