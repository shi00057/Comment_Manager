<%@ Page Title="Home" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Default.aspx.cs" Inherits="CommentManager.Default" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <section class="page-header">
        <div>
            <h1>Report review comments</h1>
            <p class="muted">Demo entry point for employee and reviewer workflows.</p>
        </div>
    </section>
    <section class="stats">
        <a class="stat" href="/Reports.aspx"><strong>Employee</strong><span>View submitted reports and reply to reviewer comments.</span></a>
        <a class="stat" href="/Dashboard.aspx"><strong>Reviewer</strong><span>Review assigned reports, send reminders, and close reviews.</span></a>
    </section>
</asp:Content>