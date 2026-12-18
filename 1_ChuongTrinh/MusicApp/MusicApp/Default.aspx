<%@ Page Title="Trang chủ - MusicApp" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Default.aspx.cs" Inherits="MusicApp.Default" %>
<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <!-- CSS riêng cho trang chủ — Kèm cache buster -->
    <link rel="stylesheet" href="<%= ResolveUrl("~/Content/default.css?v=") + DateTime.UtcNow.Ticks %>" />
</asp:Content>
<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">

    <!-- SECTION 1: TOP 10 BÀI HÁT GỢI Ý (LƯỢT NGHE NHIỀU NHẤT) -->
    <div class="section-container">
        <div class="section-header">
            <div>
                <h2 class="section-title">
                    🔥 Top 10 bài hát gợi ý
                </h2>
                <div class="section-subtitle">10 ca khúc có lượt nghe nhiều nhất trên hệ thống</div>
            </div>
        </div>

        <div class="song-slider-wrapper">
            <!-- NÚT TRƯỢT TRÁI / PHẢI NẰM Ở 2 GÓC TRÁI & PHẢI DÃY BÀI HÁT -->
            <button type="button" class="btn-slider-nav btn-slider-prev" onclick="scrollSongSlider('sliderSuggested', -1)" title="Trượt sang trái">‹</button>
            <button type="button" class="btn-slider-nav btn-slider-next" onclick="scrollSongSlider('sliderSuggested', 1)" title="Trượt sang phải">›</button>

            <asp:Repeater ID="rptSuggestedSongs" runat="server" OnItemCommand="rptSongs_ItemCommand">
                <HeaderTemplate>
                    <div class="song-slider" id="sliderSuggested">
                </HeaderTemplate>
            <ItemTemplate>
                <div class="song-card" 
                     data-audio='<%# Eval("path") %>'
                     data-title='<%# HttpUtility.HtmlAttributeEncode(Eval("title").ToString()) %>'
                     data-artist='<%# HttpUtility.HtmlAttributeEncode(Eval("artist").ToString()) %>'
                     data-cover='<%# Eval("cover") %>'
                     data-id='<%# Eval("id") %>'
                     onclick="playSong('<%# Eval("path") %>', '<%# HttpUtility.JavaScriptStringEncode(Eval("title").ToString()) %>', '<%# HttpUtility.JavaScriptStringEncode(Eval("artist").ToString()) %>', '<%# Eval("cover") %>', '<%# Eval("id") %>')"
                     ondblclick="playSong('<%# Eval("path") %>', '<%# HttpUtility.JavaScriptStringEncode(Eval("title").ToString()) %>', '<%# HttpUtility.JavaScriptStringEncode(Eval("artist").ToString()) %>', '<%# Eval("cover") %>', '<%# Eval("id") %>'); openTheaterLyrics();"
                     title="Bấm để phát • Nhấp đúp (Double-click) để xem lời toàn màn hình">
                    
                    <div class="song-img-wrapper">
                        <!-- SỐ THỨ TỰ BÀI HÁT -->
                        <span class="song-index-badge">#<%# Container.ItemIndex + 1 %></span>

                        <!-- PLAY OVERLAY — Hiện khi hover -->
                        <div class="play-overlay"></div>

                        <img src='<%# Eval("cover") %>' alt="Cover" loading="lazy" />
                    </div>

                    <h3><%# Eval("title") %></h3>
                    <p><%# Eval("artist") %></p>
                    <div class="song-plays-tag suggested">
                        🎧 <span class="song-play-count-<%# Eval("id") %>"><%# Eval("play_count") %></span> lượt nghe
                    </div>
                </div>
            </ItemTemplate>
            <FooterTemplate>
                    </div>
                </FooterTemplate>
            </asp:Repeater>
        </div>

        <asp:Panel ID="pnlNoSuggestions" runat="server" Visible="false">
            <div class="empty-box">
                <span class="empty-icon">🎧</span>
                <strong>Chưa có bài hát nào trong danh sách gợi ý</strong>
                <p style="margin-top: 5px; font-size: 12px; color: #777;">Hãy thưởng thức các bài hát phía dưới để bài hát được xếp hạng nhé!</p>
            </div>
        </asp:Panel>
    </div>

    <!-- SECTION 2: TẤT CẢ BÀI HÁT -->
    <div class="section-container">
        <div class="section-header">
            <div>
                <h2 class="section-title">
                    🎵 Tất cả bài hát
                </h2>
                <div class="section-subtitle">Toàn bộ danh mục bài hát có trên hệ thống</div>
            </div>
        </div>

        <div class="song-slider-wrapper">
            <!-- NÚT TRƯỢT TRÁI / PHẢI NẰM Ở 2 GÓC TRÁI & PHẢI DÃY BÀI HÁT -->
            <button type="button" class="btn-slider-nav btn-slider-prev" onclick="scrollSongSlider('sliderAll', -1)" title="Trượt sang trái">‹</button>
            <button type="button" class="btn-slider-nav btn-slider-next" onclick="scrollSongSlider('sliderAll', 1)" title="Trượt sang phải">›</button>

            <asp:Repeater ID="rptAllSongs" runat="server" OnItemCommand="rptSongs_ItemCommand">
                <HeaderTemplate>
                    <div class="song-slider" id="sliderAll">
                </HeaderTemplate>
            <ItemTemplate>
                <div class="song-card" 
                     data-audio='<%# Eval("path") %>'
                     data-title='<%# HttpUtility.HtmlAttributeEncode(Eval("title").ToString()) %>'
                     data-artist='<%# HttpUtility.HtmlAttributeEncode(Eval("artist").ToString()) %>'
                     data-cover='<%# Eval("cover") %>'
                     data-id='<%# Eval("id") %>'
                     onclick="playSong('<%# Eval("path") %>', '<%# HttpUtility.JavaScriptStringEncode(Eval("title").ToString()) %>', '<%# HttpUtility.JavaScriptStringEncode(Eval("artist").ToString()) %>', '<%# Eval("cover") %>', '<%# Eval("id") %>')"
                     ondblclick="playSong('<%# Eval("path") %>', '<%# HttpUtility.JavaScriptStringEncode(Eval("title").ToString()) %>', '<%# HttpUtility.JavaScriptStringEncode(Eval("artist").ToString()) %>', '<%# Eval("cover") %>', '<%# Eval("id") %>'); openTheaterLyrics();"
                     title="Bấm để phát • Nhấp đúp (Double-click) để xem lời toàn màn hình">
                    
                    <div class="song-img-wrapper">
                        <!-- SỐ THỨ TỰ BÀI HÁT -->
                        <span class="song-index-badge">#<%# Container.ItemIndex + 1 %></span>

                        <!-- PLAY OVERLAY — Hiện khi hover -->
                        <div class="play-overlay"></div>

                        <img src='<%# Eval("cover") %>' alt="Cover" loading="lazy" />
                    </div>

                    <h3><%# Eval("title") %></h3>
                    <p><%# Eval("artist") %></p>
                    <div class="song-plays-tag">
                        🎧 <span class="song-play-count-<%# Eval("id") %>"><%# Eval("play_count") %></span> lượt nghe
                    </div>
                </div>
            </ItemTemplate>
            <FooterTemplate>
                    </div>
                </FooterTemplate>
            </asp:Repeater>
        </div>

        <asp:Panel ID="pnlNoSongs" runat="server" Visible="false">
            <div class="empty-box">
                <span class="empty-icon">📁</span>
                <strong>Chưa có bài hát nào trong hệ thống</strong>
                <p style="margin-top: 5px; font-size: 12px; color: #777;">Hãy truy cập trang Quản lý để tải lên bài hát đầu tiên!</p>
            </div>
        </asp:Panel>
    </div>
</asp:Content>