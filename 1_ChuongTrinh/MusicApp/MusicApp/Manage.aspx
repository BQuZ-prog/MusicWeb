<%@ Page Title="Quản Lý - MusicApp" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Manage.aspx.cs" Inherits="MusicApp.Manage" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <!-- CSS riêng cho trang Quản Lý — Tách ra file riêng để trình duyệt cache -->
    <link rel="stylesheet" href="<%= ResolveUrl("~/Content/manage.css") %>" />
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="manage-container">
        <!-- TIÊU ĐỀ & THỐNG KÊ NHANH -->
        <div class="manage-header">
            <div>
                <h1>⚙️ Trung Tâm Quản Lý</h1>
                <p style="color: #b3b3b3; font-size: 14px; margin-top: 4px;">Quản lý và chỉnh sửa thông tin ca sĩ, bài hát và ảnh bìa trong hệ thống</p>
            </div>
            
            <div class="stats-bar">
                <div class="stat-card">
                    <div class="icon">🎤</div>
                    <div>
                        <div class="val"><asp:Literal ID="litArtistCount" runat="server">0</asp:Literal></div>
                        <div class="lbl">Ca sĩ</div>
                    </div>
                </div>
                <div class="stat-card">
                    <div class="icon">🎵</div>
                    <div>
                        <div class="val"><asp:Literal ID="litSongCount" runat="server">0</asp:Literal></div>
                        <div class="lbl">Bài hát</div>
                    </div>
                </div>
                <div class="stat-card" style="border-left: 3px solid #1db954;">
                    <div class="icon">🧹</div>
                    <div>
                        <div class="val" style="font-size: 14px;">
                            <asp:LinkButton ID="btnCleanDiskNow" runat="server" OnClick="btnCleanDiskNow_Click" style="color: #1db954; text-decoration: none;" title="Bấm để quét và dọn sạch các file rác dư thừa trên ổ cứng ngay">Dọn Rác Ổ Cứng</asp:LinkButton>
                        </div>
                        <div class="lbl">
                            <asp:Literal ID="litDiskStatus" runat="server">Tự động dọn rác: Bật</asp:Literal>
                        </div>
                    </div>
                </div>
            </div>
        </div>

        <!-- HIDDEN FIELDS LƯU TRẠNG THÁI -->
        <asp:HiddenField ID="hfActiveTab" runat="server" Value="artists" />
        <asp:HiddenField ID="hfEditArtistId" runat="server" Value="" />
        <asp:HiddenField ID="hfEditSongId" runat="server" Value="" />

        <!-- NÚT CHUYỂN TAB -->
        <div class="tab-nav">
            <button type="button" class="tab-btn <%= hfActiveTab.Value == "artists" || string.IsNullOrEmpty(hfActiveTab.Value) ? "active" : "" %>" id="btnTabArtists" onclick="switchTab('artists')">
                🎤 Quản Lý Ca Sĩ
            </button>
            <button type="button" class="tab-btn <%= hfActiveTab.Value == "songs" ? "active" : "" %>" id="btnTabSongs" onclick="switchTab('songs')">
                🎵 Quản Lý Bài Hát
            </button>
        </div>

        <!-- ==================== TAB 1: QUẢN LÝ CA SĨ ==================== -->
        <div class="tab-content <%= hfActiveTab.Value == "artists" || string.IsNullOrEmpty(hfActiveTab.Value) ? "active" : "" %>" id="tabContentArtists">
            <div class="grid-layout">
                <!-- FORM THÊM / SỬA CA SĨ -->
                <div class="panel-card">
                    <div class="panel-title <%= !string.IsNullOrEmpty(hfEditArtistId.Value) ? "editing" : "" %>">
                        <asp:Literal ID="litArtistFormTitle" runat="server">➕ Thêm Ca Sĩ Mới</asp:Literal>
                    </div>

                    <div class="form-group">
                        <label>Tên ca sĩ (*):</label>
                        <asp:TextBox ID="txtArtistName" runat="server" CssClass="form-control" placeholder="Nhập tên ca sĩ/nhóm nhạc..."></asp:TextBox>
                    </div>

                    <!-- Hiển thị ảnh hiện tại khi đang sửa -->
                    <asp:Panel ID="pnlArtistCurrentImg" runat="server" Visible="false" CssClass="preview-box">
                        <asp:Image ID="imgArtistCurrent" runat="server" CssClass="preview-img" />
                        <div>
                            <div style="font-weight: bold; color: #fff; font-size: 13px;">Avatar hiện tại</div>
                            <div class="preview-text">Tải ảnh mới bên dưới nếu muốn thay đổi</div>
                        </div>
                    </asp:Panel>

                    <div class="form-group">
                        <label><asp:Literal ID="litArtistImgLabel" runat="server">Ảnh đại diện (Avatar):</asp:Literal></label>
                        <asp:FileUpload ID="fuArtistImage" runat="server" CssClass="form-control" accept=".jpg,.jpeg,.png,.webp" />
                        <small style="color: #727272; display: block; margin-top: 4px;">Định dạng: JPG, PNG, WEBP</small>
                    </div>

                    <asp:Button ID="btnAddArtist" runat="server" Text="➕ Thêm Ca Sĩ" CssClass="btn-submit" OnClick="btnAddArtist_Click" />
                    <asp:Button ID="btnCancelArtistEdit" runat="server" Text="❌ Hủy bỏ chỉnh sửa" CssClass="btn-cancel" Visible="false" OnClick="btnCancelArtistEdit_Click" />
                    <asp:Label ID="lblArtistMsg" runat="server" CssClass="msg-box" Visible="false"></asp:Label>
                </div>

                <!-- DANH SÁCH CA SĨ -->
                <div class="panel-card">
                    <div class="panel-title" style="justify-content: space-between;">
                        <span>📋 Danh Sách Ca Sĩ</span>
                    </div>

                    <div class="table-responsive">
                        <table class="custom-table">
                            <thead>
                                <tr>
                                    <th style="width: 55px; text-align: center;">STT</th>
                                    <th style="width: 65px;">Avatar</th>
                                    <th>Tên ca sĩ</th>
                                    <th style="width: 100px;">Số bài</th>
                                    <th style="width: 150px;">Hành động</th>
                                </tr>
                            </thead>
                            <tbody>
                                <asp:Repeater ID="rptArtists" runat="server" OnItemCommand="rptArtists_ItemCommand">
                                    <ItemTemplate>
                                        <tr>
                                            <td style="text-align: center;">
                                                <span class="badge-stt"><%# Container.ItemIndex + 1 %></span>
                                            </td>
                                            <td>
                                                <img src='<%# Eval("image") %>' alt='<%# Eval("name") %>' class="avatar-img" onerror="this.src='Uploads/Images/default-artist.jpg';" />
                                            </td>
                                            <td>
                                                <strong style="color: #fff;"><%# Eval("name") %></strong>
                                            </td>
                                            <td>
                                                <span class="badge-count"><%# Eval("SongCount") %> bài</span>
                                            </td>
                                            <td>
                                                <div class="actions-cell">
                                                    <asp:LinkButton ID="btnEditArtist" runat="server" CssClass="btn-table-edit"
                                                        CommandName="EditArtist" CommandArgument='<%# Eval("id") %>' title="Chỉnh sửa ca sĩ">
                                                        ✏️ Sửa
                                                    </asp:LinkButton>
                                                    <asp:LinkButton ID="btnDeleteArtist" runat="server" CssClass="btn-table-del"
                                                        CommandName="DeleteArtist" CommandArgument='<%# Eval("id") %>'
                                                        OnClientClick="return confirm('Bạn có chắc chắn muốn xóa ca sĩ này không?');" title="Xóa ca sĩ">
                                                        🗑️ Xóa
                                                    </asp:LinkButton>
                                                </div>
                                            </td>
                                        </tr>
                                    </ItemTemplate>
                                </asp:Repeater>
                            </tbody>
                        </table>

                        <asp:Panel ID="pnlNoArtists" runat="server" Visible="false" CssClass="empty-state">
                            <span>🎤</span>
                            Chưa có ca sĩ nào trong hệ thống. Hãy thêm mới bên cạnh!
                        </asp:Panel>
                    </div>
                </div>
            </div>
        </div>

        <!-- ==================== TAB 2: QUẢN LÝ BÀI HÁT ==================== -->
        <div class="tab-content <%= hfActiveTab.Value == "songs" ? "active" : "" %>" id="tabContentSongs">
            <div class="grid-layout">
                <!-- FORM THÊM / SỬA BÀI HÁT -->
                <div class="panel-card">
                    <div class="panel-title <%= !string.IsNullOrEmpty(hfEditSongId.Value) ? "editing" : "" %>">
                        <asp:Literal ID="litSongFormTitle" runat="server">📤 Đăng Tải Bài Hát Mới</asp:Literal>
                    </div>

                    <div class="form-group">
                        <label>Tên bài hát (*):</label>
                        <asp:TextBox ID="txtSongTitle" runat="server" CssClass="form-control" placeholder="Nhập tên bài hát..."></asp:TextBox>
                    </div>

                    <div class="form-group">
                        <label>Ca sĩ trình bày (*):</label>
                        <asp:DropDownList ID="ddlSongArtist" runat="server" CssClass="form-control"></asp:DropDownList>
                    </div>

                    <!-- Hiển thị ảnh bìa hiện tại khi đang sửa -->
                    <asp:Panel ID="pnlSongCurrentCover" runat="server" Visible="false" CssClass="preview-box">
                        <asp:Image ID="imgSongCurrentCover" runat="server" CssClass="preview-img" />
                        <div>
                            <div style="font-weight: bold; color: #fff; font-size: 13px;">
                                <asp:Literal ID="litSongCoverSource" runat="server">Ảnh bìa hiện tại</asp:Literal>
                            </div>
                            <div class="preview-text">Tải ảnh mới bên dưới nếu muốn đổi</div>
                        </div>
                    </asp:Panel>

                    <div class="form-group">
                        <label>Ảnh bìa riêng của bài hát (Tùy chọn):</label>
                        <asp:FileUpload ID="fuSongCover" runat="server" CssClass="form-control" accept=".jpg,.jpeg,.png,.webp" />
                        <small style="color: #727272; display: block; margin-top: 4px;">💡 Nếu không chọn, bài hát sẽ tự động lấy ảnh của ca sĩ</small>
                    </div>

                    <div class="form-group">
                        <label><asp:Literal ID="litSongAudioLabel" runat="server">Tệp nhạc (.mp3) (*):</asp:Literal></label>
                        <asp:FileUpload ID="fuSongAudio" runat="server" CssClass="form-control" accept=".mp3" />
                        <asp:Label ID="lblCurrentAudioNote" runat="server" Visible="false" style="color: #1db954; font-size: 12px; display: block; margin-top: 4px;"></asp:Label>
                        <small style="color: #727272; display: block; margin-top: 4px;">Định dạng hỗ trợ: MP3</small>
                    </div>

                    <div class="form-group">
                        <label>Lời bài hát (Lyrics - Tùy chọn):</label>
                        <asp:TextBox ID="txtSongLyrics" runat="server" CssClass="form-control" TextMode="MultiLine" Rows="5" placeholder="Nhập hoặc dán lời bài hát vào đây (hỗ trợ xuống dòng)..."></asp:TextBox>
                        <small style="color: #727272; display: block; margin-top: 4px;">💡 Lời bài hát sẽ hiển thị trên thanh Sidebar mờ và Màn hình lớn khi phát nhạc</small>
                    </div>

                    <asp:Button ID="btnUploadSong" runat="server" Text="📤 Tải Lên Bài Hát" CssClass="btn-submit" OnClick="btnUploadSong_Click" />
                    <asp:Button ID="btnCancelSongEdit" runat="server" Text="❌ Hủy bỏ chỉnh sửa" CssClass="btn-cancel" Visible="false" OnClick="btnCancelSongEdit_Click" />
                    <asp:Label ID="lblSongMsg" runat="server" CssClass="msg-box" Visible="false"></asp:Label>
                </div>

                <!-- DANH SÁCH BÀI HÁT -->
                <div class="panel-card">
                    <div class="panel-title" style="justify-content: space-between;">
                        <span>🎶 Danh Sách Bài Hát</span>
                    </div>

                    <div class="table-responsive">
                        <table class="custom-table">
                            <thead>
                                <tr>
                                    <th style="width: 55px; text-align: center;">STT</th>
                                    <th style="width: 60px;">Cover</th>
                                    <th>Tên bài hát</th>
                                    <th>Ca sĩ</th>
                                    <th style="width: 85px; text-align: center;">Lời bài hát</th>
                                    <th style="width: 50px; text-align: center;">Phát</th>
                                    <th style="width: 140px;">Hành động</th>
                                </tr>
                            </thead>
                            <tbody>
                                <asp:Repeater ID="rptSongs" runat="server" OnItemCommand="rptSongs_ItemCommand">
                                    <ItemTemplate>
                                        <tr>
                                            <td style="text-align: center;">
                                                <span class="badge-stt"><%# Container.ItemIndex + 1 %></span>
                                            </td>
                                            <td>
                                                <img src='<%# Eval("cover") %>' alt="Cover" class="song-cover-img" onerror="this.src='Uploads/Images/default-artist.jpg';" />
                                                <%# Convert.ToString(Eval("HasCustomCover")) == "1" ? "<span class='badge-cover-type'>Ảnh riêng</span>" : "" %>
                                            </td>
                                            <td>
                                                <strong style="color: #fff;"><%# Eval("title") %></strong>
                                            </td>
                                            <td style="color: #b3b3b3;">
                                                <%# Eval("artist") %>
                                            </td>
                                            <td style="text-align: center;">
                                                <%# !string.IsNullOrEmpty(Eval("lyrics") as string) ? "<span class='badge-count' style='color:#1db954; font-size:11px;'>🎙️ Có lời</span>" : "<span class='badge-cover-type' style='font-size:11px;'>Chưa có</span>" %>
                                            </td>
                                            <td style="text-align: center;">
                                                <a href="javascript:void(0);" class="btn-table-play" 
                                                   onclick="playSong('<%# Eval("path") %>', '<%# HttpUtility.JavaScriptStringEncode(Eval("title").ToString()) %>', '<%# HttpUtility.JavaScriptStringEncode(Eval("artist").ToString()) %>', '<%# Eval("cover") %>', '<%# Eval("id") %>')"
                                                   title="Nghe bài hát này">
                                                    ▶
                                                </a>
                                            </td>
                                            <td>
                                                <div class="actions-cell">
                                                    <asp:LinkButton ID="btnEditSong" runat="server" CssClass="btn-table-edit"
                                                        CommandName="EditSong" CommandArgument='<%# Eval("id") %>' title="Chỉnh sửa bài hát">
                                                        ✏️ Sửa
                                                    </asp:LinkButton>
                                                    <asp:LinkButton ID="btnDeleteSong" runat="server" CssClass="btn-table-del"
                                                        CommandName="DeleteSong" CommandArgument='<%# Eval("id") %>'
                                                        OnClientClick="return confirm('Bạn có chắc chắn muốn xóa vĩnh viễn bài hát này không?');" title="Xóa bài hát">
                                                        🗑️ Xóa
                                                    </asp:LinkButton>
                                                </div>
                                            </td>
                                        </tr>
                                    </ItemTemplate>
                                </asp:Repeater>
                            </tbody>
                        </table>

                        <asp:Panel ID="pnlNoSongs" runat="server" Visible="false" CssClass="empty-state">
                            <span>🎵</span>
                            Chưa có bài hát nào trong hệ thống. Hãy tải lên bài hát đầu tiên!
                        </asp:Panel>
                    </div>
                </div>
            </div>
        </div>
    </div>

    <!-- JAVASCRIPT ĐIỀU KHIỂN CHUYỂN TAB & DUY TRÌ TRẠNG THÁI -->
    <script type="text/javascript">
        function switchTab(tabName) {
            var hf = document.getElementById('<%= hfActiveTab.ClientID %>');
            if (hf) {
                hf.value = tabName;
            }

            var tabArtists = document.getElementById('tabContentArtists');
            var tabSongs = document.getElementById('tabContentSongs');
            var btnArtists = document.getElementById('btnTabArtists');
            var btnSongs = document.getElementById('btnTabSongs');

            if (tabArtists && tabSongs && btnArtists && btnSongs) {
                if (tabName === 'artists') {
                    tabArtists.classList.add('active');
                    tabSongs.classList.remove('active');
                    btnArtists.classList.add('active');
                    btnSongs.classList.remove('active');
                } else {
                    tabSongs.classList.add('active');
                    tabArtists.classList.remove('active');
                    btnSongs.classList.add('active');
                    btnArtists.classList.remove('active');
                }
            }
        }

        function restoreActiveTab() {
            var hf = document.getElementById('<%= hfActiveTab.ClientID %>');
            var currentTab = (hf && hf.value) ? hf.value : 'artists';
            switchTab(currentTab);

            // Nếu đang trong chế độ sửa, tự động cuộn nhẹ đến đầu form
            var editArtistId = document.getElementById('<%= hfEditArtistId.ClientID %>');
            var editSongId = document.getElementById('<%= hfEditSongId.ClientID %>');
            if ((editArtistId && editArtistId.value) || (editSongId && editSongId.value)) {
                var formElement = (currentTab === 'artists') 
                    ? document.getElementById('tabContentArtists') 
                    : document.getElementById('tabContentSongs');
                if (formElement) {
                    formElement.scrollIntoView({ behavior: 'smooth', block: 'start' });
                }
            }
        }

        // 1. Chạy khi trang web tải xong lần đầu
        if (document.readyState === 'loading') {
            document.addEventListener('DOMContentLoaded', restoreActiveTab);
        } else {
            restoreActiveTab();
        }

        // 2. Chạy sau mỗi lần UpdatePanel AJAX Postback (Khắc phục triệt để lỗi văng tab khi bấm Sửa)
        if (typeof Sys !== 'undefined' && Sys.WebForms && Sys.WebForms.PageRequestManager) {
            Sys.WebForms.PageRequestManager.getInstance().add_pageLoaded(function () {
                restoreActiveTab();
            });
        }
    </script>
</asp:Content>
