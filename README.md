# MusicWeb (`MusicApp`)

Ứng dụng web nghe nhạc trực tuyến xây dựng trên nền tảng **ASP.NET WebForms (.NET Framework 4.7.2)** và **SQL Server**, hỗ trợ phát nhạc liên tục khi chuyển trang, hiển thị lời bài hát (Sidebar & Theater View) và trang quản lý ca sĩ, bài hát, file media.

---

## Tính năng chính

### 1. Trang chủ (`Default.aspx`)
- **Top 10 bài hát gợi ý:** Hiển thị 10 bài hát có lượt nghe (`play_count`) cao nhất dưới dạng thanh trượt ngang (slider).
- **Tất cả bài hát:** Liệt kê toàn bộ bài hát trong hệ thống.
- **Tìm kiếm:** Tìm bài hát theo tên bài hát hoặc tên ca sĩ từ thanh tìm kiếm trên header (`Default.aspx?q=...`).
- **Tự động đếm lượt nghe:** Gửi yêu cầu cập nhật lượt nghe lên `IncreasePlayCount.ashx` khi phát nhạc.

### 2. Trình phát nhạc toàn cục (`Site.Master` & `Scripts/music-player.js`)
- **Phát nhạc liên tục:** Nhờ `ScriptManager` và `UpdatePanel` trong `Site.Master`, thanh phát nhạc ở cuối trang không bị gián đoạn khi chuyển đổi hoặc tìm kiếm trên trang.
- **Điều khiển phát nhạc:** Play/Pause, Bài trước (Previous), Bài kế tiếp (Next), Trộn bài (Shuffle), Lặp lại (Repeat: Tắt / Danh sách / 1 bài).
- **Thanh tiến trình & âm lượng:** Kéo thả tua nhạc, điều chỉnh âm lượng và tắt tiếng (Mute).

### 3. Lời bài hát (`GetLyrics.ashx`)
- **Sidebar lời bài hát:** Mở bảng lời bài hát bên phải màn hình, đồng bộ theo tiến trình phát.
- **Music Lyrics Theater:** Nhấp đúp (double-click) vào thẻ bài hát hoặc cụm thông tin trên thanh phát nhạc để mở chế độ toàn màn hình hiển thị ảnh bìa lớn kèm lời bài hát.

### 4. Trung tâm quản lý (`Manage.aspx`)
- **Thống kê nhanh:** Hiển thị tổng số ca sĩ và tổng số bài hát hiện có trong hệ thống.
- **Quản lý Ca sĩ:** Thêm mới, chỉnh sửa tên và ảnh đại diện (`.jpg`, `.jpeg`, `.png`, `.webp`), xóa ca sĩ (có kiểm tra ràng buộc nếu ca sĩ đang có bài hát).
- **Quản lý Bài hát:** Đăng tải bài hát mới (`.mp3`), cập nhật thông tin, ảnh bìa riêng, lời bài hát (`lyrics`) và xóa bài hát.
- **Tự động giải phóng file cũ & Dọn rác ổ cứng:**
  - Sử dụng `Helpers/SongHelper.cs` để xóa file âm thanh/ảnh bìa cũ khi cập nhật hoặc xóa bài hát/ca sĩ (giữ nguyên `default-artist.jpg`).
  - Nút **Dọn Rác Ổ Cứng** quét `Uploads/Audio/` và `Uploads/Images/` để xóa các file mồ côi không còn tham chiếu trong CSDL.

---

## Công nghệ sử dụng

- **Backend:** ASP.NET WebForms, C# (.NET Framework 4.7.2), `IHttpHandler` (`.ashx`), ADO.NET (`System.Data.SqlClient`)
- **Database:** Microsoft SQL Server (`MusicAppDB`)
- **Frontend:** HTML5 Audio, CSS3 (`site.css`, `default.css`, `manage.css`), Vanilla JavaScript (`music-player.js`)
- **Công cụ phát triển:** Visual Studio (IIS Express), SQL Server Management Studio (SSMS)

---

## Cấu trúc thư mục

```text
WebsiteNgheNhac/
├── .gitignore
├── README.md
├── 1_ChuongTrinh/
│   └── MusicApp/
│       ├── MusicApp.slnx                   # Solution Visual Studio
│       ├── packages/                       # NuGet packages (Roslyn CodeDom)
│       └── MusicApp/
│           ├── Default.aspx(.cs)           # Trang chủ (Top 10 gợi ý & Tất cả bài hát)
│           ├── Manage.aspx(.cs)            # Trang quản lý ca sĩ, bài hát & dọn rác ổ cứng
│           ├── Site.Master(.cs)            # Master page (Header, UpdatePanel, Music Player, Lyrics)
│           ├── GetLyrics.ashx(.cs)         # API trả về JSON thông tin & lời bài hát
│           ├── IncreasePlayCount.ashx(.cs) # API tăng lượt nghe bài hát
│           ├── Global.asax(.cs)
│           ├── Web.config                  # Cấu hình kết nối DB & upload tối đa 50 MB
│           ├── MusicApp.csproj
│           ├── Content/                    # CSS (site.css, default.css, manage.css)
│           ├── Helpers/SongHelper.cs       # Tiện ích xóa bài hát & dọn file vật lý
│           ├── Scripts/music-player.js     # Logic trình phát nhạc & đồng bộ lyrics
│           └── Uploads/                    # Thư mục lưu Audio (.mp3) và Images
└── 2_DataBase/
    └── QLWNN/
        ├── QLWNN.ssmssln                   # Solution SSMS
        └── QLWNN/
            ├── QLWNN.ssmssqlproj
            └── SQLQuery1.sql               # Script tạo CSDL MusicAppDB và các bảng
```

---

## Cơ sở dữ liệu (`MusicAppDB`)

Script `2_DataBase/QLWNN/QLWNN/SQLQuery1.sql` khởi tạo CSDL `MusicAppDB` với các bảng:
- Bảng chính đang dùng trên web: `artists`, `songs` (liên kết khóa ngoại `artist_id`, lưu đường dẫn file `path`, `image`, `lyrics`, `play_count`).
- Các bảng mở rộng trong schema: `albums`, `genres`, `users`, `playlists`, `playlist_song`, `interactions`, `settings`, `password_resets`.

---

## Hướng dẫn cài đặt & chạy dự án

### 1. Clone mã nguồn
```bash
git clone https://github.com/BQuZ-prog/MusicWeb.git
cd MusicWeb
```

### 2. Khởi tạo cơ sở dữ liệu SQL Server
1. Mở **SQL Server Management Studio (SSMS)**.
2. Mở file `2_DataBase/QLWNN/QLWNN/SQLQuery1.sql` và chạy toàn bộ script (`Execute`) để tạo database `MusicAppDB`.
   > ⚠️ **Lưu ý:** Script có đoạn kiểm tra và xóa `MusicAppDB` cũ nếu đã tồn tại để tạo mới sạch 100%.

### 3. Cấu hình chuỗi kết nối (`Web.config`)
Mở `1_ChuongTrinh/MusicApp/MusicApp/Web.config` và cập nhật `Data Source` trong `MusicDBConn` cho khớp với tên SQL Server trên máy của bạn:

```xml
<connectionStrings>
  <add name="MusicDBConn"
       connectionString="Data Source=TEN_SERVER_CUA_BAN;Initial Catalog=MusicAppDB;Integrated Security=True"
       providerName="System.Data.SqlClient" />
</connectionStrings>
```

### 4. Mở và chạy bằng Visual Studio
1. Mở `1_ChuongTrinh/MusicApp/MusicApp.slnx` bằng **Visual Studio**.
2. Build solution và nhấn **F5** để chạy trên IIS Express (Visual Studio sẽ tự động tạo lại thư mục `bin/` và `obj/`).
3. Truy cập trang chủ (`Default.aspx`) hoặc vào `Manage.aspx` để thêm ca sĩ và tải lên bài hát (giới hạn dung lượng request mặc định trong `Web.config` là `maxRequestLength="51200"` ~ 50 MB).
