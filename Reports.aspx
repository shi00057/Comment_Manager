<%@ Page Title="Reports" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Reports.aspx.cs" Inherits="Reports" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <section class="page-header">
        <div>
            <h1>Reports</h1>
            <p class="muted"><asp:Literal ID="FilterLiteral" runat="server" /></p>
        </div>
        <a class="button secondary" href="Dashboard.aspx">Dashboard</a>
    </section>
    <asp:Panel ID="MessagePanel" CssClass="message error" Visible="false" runat="server">
        <asp:Literal ID="MessageLiteral" runat="server" />
    </asp:Panel>
    <asp:GridView ID="ReportsGrid" CssClass="grid" AutoGenerateColumns="false" GridLines="None" EmptyDataText="No reports found." runat="server">
        <Columns>
            <asp:HyperLinkField HeaderText="Report" DataTextField="Title" DataNavigateUrlFields="ReportId" DataNavigateUrlFormatString="ReportDetails.aspx?ReportId={0}" />
            <asp:BoundField HeaderText="Submitter" DataField="SubmitterName" />
            <asp:BoundField HeaderText="Status" DataField="ReviewStatus" />
            <asp:BoundField HeaderText="Submitted UTC" DataField="SubmittedAtUtc" DataFormatString="{0:yyyy-MM-dd HH:mm}" />
            <asp:BoundField HeaderText="Unread" DataField="UnreadCount" />
        </Columns>
    </asp:GridView>
</asp:Content>