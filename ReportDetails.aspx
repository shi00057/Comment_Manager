<%@ Page Title="Report Details" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="ReportDetails.aspx.cs" Inherits="ReportDetails" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <section class="page-header">
        <div>
            <h1><asp:Literal ID="TitleLiteral" runat="server" /></h1>
            <p class="muted"><asp:Literal ID="MetaLiteral" runat="server" /></p>
        </div>
        <a class="button secondary" href="Reports.aspx">Reports</a>
    </section>

    <asp:Panel ID="MessagePanel" CssClass="message" Visible="false" runat="server">
        <asp:Literal ID="MessageLiteral" runat="server" />
    </asp:Panel>

    <section class="two-col">
        <div>
            <section class="panel">
                <h2>Report</h2>
                <p><asp:Literal ID="StatusLiteral" runat="server" /></p>
                <p><asp:Literal ID="BodyLiteral" runat="server" /></p>
            </section>

            <section class="panel">
                <h2>Reviewer comments</h2>
                <asp:Repeater ID="CommentsRepeater" runat="server" OnItemDataBound="CommentsRepeater_ItemDataBound" OnItemCommand="CommentsRepeater_ItemCommand">
                    <ItemTemplate>
                        <article class="comment">
                            <div class="meta">
                                <%# Server.HtmlEncode(Eval("ReviewerName").ToString()) %> on <%# Eval("CreatedAtUtc", "{0:yyyy-MM-dd HH:mm}") %> UTC
                                <%# (bool)Eval("IsUnreadByEmployee") ? "<span class='badge unread'>Unread</span>" : "" %>
                                <%# (bool)Eval("HasEmployeeReply") ? "<span class='badge'>Replied</span>" : "<span class='badge warn'>Pending reply</span>" %>
                            </div>
                            <p><%# Server.HtmlEncode(Eval("CommentText").ToString()) %></p>
                            <asp:Repeater ID="RepliesRepeater" runat="server">
                                <ItemTemplate>
                                    <div class="reply">
                                        <div class="meta">
                                            <%# Server.HtmlEncode(Eval("EmployeeName").ToString()) %> on <%# Eval("CreatedAtUtc", "{0:yyyy-MM-dd HH:mm}") %> UTC
                                            <%# (bool)Eval("IsUnreadByReviewer") ? "<span class='badge unread'>Unread</span>" : "" %>
                                        </div>
                                        <p><%# Server.HtmlEncode(Eval("ReplyText").ToString()) %></p>
                                    </div>
                                </ItemTemplate>
                            </asp:Repeater>
                            <asp:Panel ID="EmployeeReplyPanel" CssClass="actions" Visible="false" runat="server">
                                <asp:TextBox ID="ReplyTextBox" TextMode="MultiLine" MaxLength="4000" data-counter="reply-counter" runat="server" />
                                <span class="muted"><span data-count-for="reply-counter">0</span> characters</span>
                                <asp:Button ID="ReplyButton" runat="server" Text="Reply" CommandName="Reply" CommandArgument='<%# Eval("ReviewerCommentId") %>' />
                            </asp:Panel>
                            <asp:Panel ID="ReminderPanel" CssClass="actions" Visible="false" runat="server">
                                <asp:TextBox ID="ReminderTextBox" MaxLength="500" Text="Please reply to this reviewer comment." runat="server" />
                                <asp:Button ID="ReminderButton" runat="server" Text="Send Reminder" CommandName="Reminder" CommandArgument='<%# Eval("ReviewerCommentId") %>' data-confirm="Send reminder for this comment?" />
                            </asp:Panel>
                        </article>
                    </ItemTemplate>
                </asp:Repeater>
            </section>
        </div>

        <aside>
            <asp:Panel ID="ReviewerActionsPanel" CssClass="panel" Visible="false" runat="server">
                <h2>Reviewer actions</h2>
                <div class="form-row">
                    <label for="<%= ReviewerCommentTextBox.ClientID %>">Add reviewer comment</label>
                    <asp:TextBox ID="ReviewerCommentTextBox" TextMode="MultiLine" MaxLength="4000" data-counter="comment-counter" runat="server" />
                    <p class="muted"><span data-count-for="comment-counter">0</span> characters</p>
                </div>
                <div class="actions">
                    <asp:Button ID="AddCommentButton" runat="server" Text="Add Comment" OnClick="AddCommentButton_Click" />
                    <asp:Button ID="CloseReportButton" runat="server" Text="Close Report" CssClass="button secondary" OnClick="CloseReportButton_Click" data-confirm="Close this report review?" />
                </div>
            </asp:Panel>
            <asp:Panel ID="ClosedPanel" CssClass="panel" Visible="false" runat="server">
                <span class="badge closed">Closed</span>
                <p class="muted">Comments, replies, and reminders are disabled.</p>
            </asp:Panel>
        </aside>
    </section>
</asp:Content>