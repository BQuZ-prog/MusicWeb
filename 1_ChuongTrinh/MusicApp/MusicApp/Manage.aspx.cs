using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using MusicApp.Helpers;

namespace MusicApp
{
    public partial class Manage : System.Web.UI.Page
    {
        private readonly string connString = ConfigurationManager.ConnectionStrings["MusicDBConn"].ConnectionString;

        protected void Page_Load(object sender, EventArgs e)
        {
            // Đăng ký Postback cho các nút upload file trong UpdatePanel
            ScriptManager.GetCurrent(this)?.RegisterPostBackControl(btnAddArtist);
            ScriptManager.GetCurrent(this)?.RegisterPostBackControl(btnUploadSong);

            if (!IsPostBack)
            {
                string tabParam = Request.QueryString["tab"];
                if (!string.IsNullOrEmpty(tabParam) && tabParam.ToLower() == "songs")
                {
                    hfActiveTab.Value = "songs";
                }
                else
                {
                    hfActiveTab.Value = "artists";
                }

                RefreshAllData();
            }
        }

        /// <summary>
        /// Tải lại toàn bộ dữ liệu cho trang Manage.
        /// Đã tối ưu: sử dụng 1 connection duy nhất thay vì 5 connection riêng lẻ.
        /// CleanRedundantFiles chỉ chạy khi user bấm nút, không chạy mỗi lần load trang.
        /// </summary>
        private void RefreshAllData()
        {
            using (SqlConnection conn = new SqlConnection(connString))
            {
                conn.Open();
                LoadStats(conn);
                LoadArtistsDropdown(conn);
                LoadArtistsList(conn);
                LoadSongsList(conn);
            }
        }

        #region THỐNG KÊ (STATS)
        private void LoadStats(SqlConnection conn)
        {
            using (SqlCommand cmd = new SqlCommand("SELECT COUNT(*) FROM artists", conn))
            {
                object count = cmd.ExecuteScalar();
                litArtistCount.Text = count != null ? count.ToString() : "0";
            }

            using (SqlCommand cmd = new SqlCommand("SELECT COUNT(*) FROM songs", conn))
            {
                object count = cmd.ExecuteScalar();
                litSongCount.Text = count != null ? count.ToString() : "0";
            }
        }

        protected void btnCleanDiskNow_Click(object sender, EventArgs e)
        {
            int cleaned = CleanRedundantFiles();
            if (cleaned > 0)
            {
                litDiskStatus.Text = string.Format("Đã dọn {0} file dư thừa!", cleaned);
            }
            else
            {
                litDiskStatus.Text = "Ổ cứng sạch (0 file thừa)";
            }
            RefreshAllData();
        }
        #endregion

        #region QUẢN LÝ & CHỈNH SỬA CA SĨ (ARTISTS)
        private void LoadArtistsList(SqlConnection conn)
        {
            string query = @"
                SELECT 
                    a.id, 
                    a.name, 
                    ISNULL(a.image, 'Uploads/Images/default-artist.jpg') AS image,
                    COUNT(s.id) AS SongCount
                FROM artists a
                LEFT JOIN songs s ON a.id = s.artist_id
                GROUP BY a.id, a.name, a.image
                ORDER BY a.id ASC";

            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                using (SqlDataAdapter sda = new SqlDataAdapter(cmd))
                {
                    DataTable dt = new DataTable();
                    sda.Fill(dt);

                    rptArtists.DataSource = dt;
                    rptArtists.DataBind();

                    pnlNoArtists.Visible = (dt.Rows.Count == 0);
                }
            }
        }

        protected void btnAddArtist_Click(object sender, EventArgs e)
        {
            hfActiveTab.Value = "artists";
            lblArtistMsg.Visible = true;

            string artistName = txtArtistName.Text.Trim();
            if (string.IsNullOrEmpty(artistName))
            {
                lblArtistMsg.Text = "⚠️ Vui lòng nhập tên ca sĩ!";
                lblArtistMsg.ForeColor = System.Drawing.Color.OrangeRed;
                return;
            }

            bool isEditing = !string.IsNullOrEmpty(hfEditArtistId.Value);

            // Xử lý upload ảnh nếu có file mới được chọn
            string newImagePath = null;
            if (fuArtistImage.HasFile)
            {
                string ext = Path.GetExtension(fuArtistImage.FileName).ToLower();
                string[] allowedExts = { ".jpg", ".jpeg", ".png", ".webp" };

                if (!allowedExts.Contains(ext))
                {
                    lblArtistMsg.Text = "⚠️ Chỉ chấp nhận file ảnh định dạng JPG, JPEG, PNG, WEBP!";
                    lblArtistMsg.ForeColor = System.Drawing.Color.OrangeRed;
                    return;
                }

                try
                {
                    string folderPath = Server.MapPath("~/Uploads/Images/");
                    if (!Directory.Exists(folderPath))
                    {
                        Directory.CreateDirectory(folderPath);
                    }

                    string fileName = DateTime.Now.ToString("yyyyMMddHHmmss_") + Path.GetFileName(fuArtistImage.FileName);
                    string savePath = Path.Combine(folderPath, fileName);
                    fuArtistImage.SaveAs(savePath);

                    newImagePath = "Uploads/Images/" + fileName;
                }
                catch (Exception ex)
                {
                    lblArtistMsg.Text = "❌ Lỗi khi tải ảnh: " + ex.Message;
                    lblArtistMsg.ForeColor = System.Drawing.Color.Red;
                    return;
                }
            }

            using (SqlConnection conn = new SqlConnection(connString))
            {
                conn.Open();

                if (!isEditing)
                {
                    // === THÊM MỚI CA SĨ ===
                    string finalImg = newImagePath ?? "Uploads/Images/default-artist.jpg";
                    string query = "INSERT INTO artists (name, image) VALUES (@name, @image)";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.Add("@name", SqlDbType.NVarChar, 150).Value = artistName;
                        cmd.Parameters.Add("@image", SqlDbType.NVarChar, 255).Value = finalImg;
                        cmd.ExecuteNonQuery();
                    }

                    lblArtistMsg.Text = "✅ Thêm ca sĩ mới thành công!";
                    lblArtistMsg.ForeColor = System.Drawing.Color.MediumSeaGreen;
                }
                else
                {
                    // === CẬP NHẬT / SỬA CA SĨ ===
                    int artistId = int.Parse(hfEditArtistId.Value);
                    string oldImagePath = null;

                    // Nếu có upload ảnh mới, lấy ảnh cũ để xóa file trên ổ cứng
                    if (newImagePath != null)
                    {
                        using (SqlCommand cmdGetOld = new SqlCommand("SELECT image FROM artists WHERE id = @id", conn))
                        {
                            cmdGetOld.Parameters.Add("@id", SqlDbType.Int).Value = artistId;
                            object res = cmdGetOld.ExecuteScalar();
                            if (res != null && res != DBNull.Value)
                            {
                                oldImagePath = res.ToString();
                            }
                        }
                    }

                    string query;
                    if (newImagePath != null)
                    {
                        query = "UPDATE artists SET name = @name, image = @image, updated_at = GETDATE() WHERE id = @id";
                    }
                    else
                    {
                        query = "UPDATE artists SET name = @name, updated_at = GETDATE() WHERE id = @id";
                    }

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.Add("@name", SqlDbType.NVarChar, 150).Value = artistName;
                        cmd.Parameters.Add("@id", SqlDbType.Int).Value = artistId;
                        if (newImagePath != null)
                        {
                            cmd.Parameters.Add("@image", SqlDbType.NVarChar, 255).Value = newImagePath;
                        }
                        cmd.ExecuteNonQuery();
                    }

                    // TỰ ĐỘNG XÓA ẢNH CŨ TRÊN Ổ CỨNG NẾU ĐÃ CHỌN ẢNH MỚI
                    if (newImagePath != null && !string.IsNullOrEmpty(oldImagePath))
                    {
                        SongHelper.DeletePhysicalFile(oldImagePath);
                    }

                    lblArtistMsg.Text = "✅ Cập nhật ca sĩ thành công! (Đã tự động giải phóng ảnh cũ trên ổ cứng)";
                    lblArtistMsg.ForeColor = System.Drawing.Color.MediumSeaGreen;
                }
            }

            ResetArtistForm();
            RefreshAllData();
        }

        protected void rptArtists_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            hfActiveTab.Value = "artists";

            if (e.CommandName == "EditArtist")
            {
                int artistId = Convert.ToInt32(e.CommandArgument);

                using (SqlConnection conn = new SqlConnection(connString))
                {
                    conn.Open();
                    string query = "SELECT name, image FROM artists WHERE id = @id";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.Add("@id", SqlDbType.Int).Value = artistId;
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                string name = reader["name"].ToString();
                                string image = reader["image"] != DBNull.Value ? reader["image"].ToString() : "Uploads/Images/default-artist.jpg";

                                hfEditArtistId.Value = artistId.ToString();
                                txtArtistName.Text = name;
                                litArtistFormTitle.Text = "✏️ Chỉnh Sửa Ca Sĩ: " + name;
                                btnAddArtist.Text = "💾 Cập Nhật Ca Sĩ";
                                btnCancelArtistEdit.Visible = true;

                                pnlArtistCurrentImg.Visible = true;
                                imgArtistCurrent.ImageUrl = image;
                                litArtistImgLabel.Text = "Đổi ảnh đại diện (để trống nếu giữ nguyên):";

                                lblArtistMsg.Visible = false;
                            }
                        }
                    }
                }
            }
            else if (e.CommandName == "DeleteArtist")
            {
                int artistId = Convert.ToInt32(e.CommandArgument);

                using (SqlConnection conn = new SqlConnection(connString))
                {
                    conn.Open();

                    // Kiểm tra xem ca sĩ có bài hát nào không
                    using (SqlCommand cmdCheck = new SqlCommand("SELECT COUNT(*) FROM songs WHERE artist_id = @artist_id", conn))
                    {
                        cmdCheck.Parameters.Add("@artist_id", SqlDbType.Int).Value = artistId;
                        int songCount = (int)cmdCheck.ExecuteScalar();

                        if (songCount > 0)
                        {
                            lblArtistMsg.Visible = true;
                            lblArtistMsg.Text = string.Format("⚠️ Không thể xóa: Ca sĩ này đang có {0} bài hát trong hệ thống. Hãy xóa bài hát trước!", songCount);
                            lblArtistMsg.ForeColor = System.Drawing.Color.OrangeRed;
                            return;
                        }
                    }

                    // Lấy ảnh để xóa file vật lý trên ổ cứng
                    string imgPath = "";
                    using (SqlCommand cmdGetImg = new SqlCommand("SELECT image FROM artists WHERE id = @id", conn))
                    {
                        cmdGetImg.Parameters.Add("@id", SqlDbType.Int).Value = artistId;
                        object result = cmdGetImg.ExecuteScalar();
                        if (result != null && result != DBNull.Value)
                        {
                            imgPath = result.ToString();
                        }
                    }

                    // Xóa bản ghi trong Database
                    using (SqlCommand cmdDel = new SqlCommand("DELETE FROM artists WHERE id = @id", conn))
                    {
                        cmdDel.Parameters.Add("@id", SqlDbType.Int).Value = artistId;
                        cmdDel.ExecuteNonQuery();
                    }

                    // Tự động xóa file ảnh vật lý trên ổ cứng (dùng helper class)
                    SongHelper.DeletePhysicalFile(imgPath);
                }

                lblArtistMsg.Visible = true;
                lblArtistMsg.Text = "✅ Đã xóa ca sĩ thành công!";
                lblArtistMsg.ForeColor = System.Drawing.Color.MediumSeaGreen;

                ResetArtistForm();
                RefreshAllData();
            }
        }

        protected void btnCancelArtistEdit_Click(object sender, EventArgs e)
        {
            ResetArtistForm();
            lblArtistMsg.Visible = false;
            hfActiveTab.Value = "artists";
        }

        private void ResetArtistForm()
        {
            hfEditArtistId.Value = "";
            txtArtistName.Text = "";
            litArtistFormTitle.Text = "➕ Thêm Ca Sĩ Mới";
            btnAddArtist.Text = "➕ Thêm Ca Sĩ";
            btnCancelArtistEdit.Visible = false;
            pnlArtistCurrentImg.Visible = false;
            litArtistImgLabel.Text = "Ảnh đại diện (Avatar):";
        }
        #endregion

        #region QUẢN LÝ & CHỈNH SỬA BÀI HÁT (SONGS)
        private void LoadArtistsDropdown(SqlConnection conn)
        {
            string query = "SELECT id, name FROM artists ORDER BY name ASC";
            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                using (SqlDataAdapter sda = new SqlDataAdapter(cmd))
                {
                    DataTable dt = new DataTable();
                    sda.Fill(dt);

                    ddlSongArtist.DataSource = dt;
                    ddlSongArtist.DataTextField = "name";
                    ddlSongArtist.DataValueField = "id";
                    ddlSongArtist.DataBind();

                    ddlSongArtist.Items.Insert(0, new ListItem("-- Chọn ca sĩ --", ""));
                }
            }
        }

        private void LoadSongsList(SqlConnection conn)
        {
            // Ưu tiên s.image (ảnh riêng của bài hát), nếu không có thì lấy a.image của ca sĩ!
            string query = @"
                SELECT 
                    s.id,
                    s.title,
                    s.path,
                    s.lyrics,
                    s.image AS song_cover,
                    ISNULL(a.name, N'Chưa rõ') AS artist,
                    COALESCE(NULLIF(s.image, ''), a.image, 'Uploads/Images/default-artist.jpg') AS cover,
                    CASE WHEN s.image IS NOT NULL AND s.image <> '' THEN 1 ELSE 0 END AS HasCustomCover
                FROM songs s
                LEFT JOIN artists a ON s.artist_id = a.id
                ORDER BY s.id ASC";

            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                using (SqlDataAdapter sda = new SqlDataAdapter(cmd))
                {
                    DataTable dt = new DataTable();
                    sda.Fill(dt);

                    rptSongs.DataSource = dt;
                    rptSongs.DataBind();

                    pnlNoSongs.Visible = (dt.Rows.Count == 0);
                }
            }
        }

        protected void btnUploadSong_Click(object sender, EventArgs e)
        {
            hfActiveTab.Value = "songs";
            lblSongMsg.Visible = true;

            string title = txtSongTitle.Text.Trim();
            string artistId = ddlSongArtist.SelectedValue;
            string lyrics = txtSongLyrics.Text.Trim();

            if (string.IsNullOrEmpty(title))
            {
                lblSongMsg.Text = "⚠️ Vui lòng nhập tên bài hát!";
                lblSongMsg.ForeColor = System.Drawing.Color.OrangeRed;
                return;
            }

            if (string.IsNullOrEmpty(artistId))
            {
                lblSongMsg.Text = "⚠️ Vui lòng chọn ca sĩ!";
                lblSongMsg.ForeColor = System.Drawing.Color.OrangeRed;
                return;
            }

            bool isEditing = !string.IsNullOrEmpty(hfEditSongId.Value);

            // Bắt buộc chọn file audio khi thêm mới
            if (!isEditing && !fuSongAudio.HasFile)
            {
                lblSongMsg.Text = "⚠️ Vui lòng chọn tệp nhạc (.mp3)!";
                lblSongMsg.ForeColor = System.Drawing.Color.OrangeRed;
                return;
            }

            // 1. Xử lý tải lên file audio (nếu có chọn)
            string newAudioPath = null;
            if (fuSongAudio.HasFile)
            {
                string ext = Path.GetExtension(fuSongAudio.FileName).ToLower();
                if (ext != ".mp3")
                {
                    lblSongMsg.Text = "⚠️ Chỉ chấp nhận tệp âm thanh định dạng .mp3!";
                    lblSongMsg.ForeColor = System.Drawing.Color.OrangeRed;
                    return;
                }

                try
                {
                    string folderPath = Server.MapPath("~/Uploads/Audio/");
                    if (!Directory.Exists(folderPath))
                    {
                        Directory.CreateDirectory(folderPath);
                    }

                    string fileName = DateTime.Now.ToString("yyyyMMddHHmmss_") + Path.GetFileName(fuSongAudio.FileName);
                    string savePath = Path.Combine(folderPath, fileName);
                    fuSongAudio.SaveAs(savePath);

                    newAudioPath = "Uploads/Audio/" + fileName;
                }
                catch (Exception ex)
                {
                    lblSongMsg.Text = "❌ Lỗi lưu file nhạc: " + ex.Message;
                    lblSongMsg.ForeColor = System.Drawing.Color.Red;
                    return;
                }
            }

            // 2. Xử lý tải lên ảnh bìa riêng của bài hát (nếu có chọn)
            string newCoverPath = null;
            if (fuSongCover.HasFile)
            {
                string imgExt = Path.GetExtension(fuSongCover.FileName).ToLower();
                string[] allowedImgExts = { ".jpg", ".jpeg", ".png", ".webp" };

                if (!allowedImgExts.Contains(imgExt))
                {
                    lblSongMsg.Text = "⚠️ Ảnh bìa chỉ chấp nhận định dạng JPG, JPEG, PNG, WEBP!";
                    lblSongMsg.ForeColor = System.Drawing.Color.OrangeRed;
                    return;
                }

                try
                {
                    string imgFolder = Server.MapPath("~/Uploads/Images/");
                    if (!Directory.Exists(imgFolder))
                    {
                        Directory.CreateDirectory(imgFolder);
                    }

                    string coverName = "song_" + DateTime.Now.ToString("yyyyMMddHHmmss_") + Path.GetFileName(fuSongCover.FileName);
                    string saveCoverPath = Path.Combine(imgFolder, coverName);
                    fuSongCover.SaveAs(saveCoverPath);

                    newCoverPath = "Uploads/Images/" + coverName;
                }
                catch (Exception ex)
                {
                    lblSongMsg.Text = "❌ Lỗi lưu ảnh bìa bài hát: " + ex.Message;
                    lblSongMsg.ForeColor = System.Drawing.Color.Red;
                    return;
                }
            }

            using (SqlConnection conn = new SqlConnection(connString))
            {
                conn.Open();

                if (!isEditing)
                {
                    // === THÊM MỚI BÀI HÁT ===
                    string query = "INSERT INTO songs (title, artist_id, path, image, lyrics) VALUES (@title, @artist_id, @path, @image, @lyrics)";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.Add("@title", SqlDbType.NVarChar, 200).Value = title;
                        cmd.Parameters.Add("@artist_id", SqlDbType.Int).Value = int.Parse(artistId);
                        cmd.Parameters.Add("@path", SqlDbType.NVarChar, 255).Value = newAudioPath;
                        cmd.Parameters.Add("@image", SqlDbType.NVarChar, 255).Value = (object)newCoverPath ?? DBNull.Value;
                        cmd.Parameters.Add("@lyrics", SqlDbType.NVarChar, -1).Value = string.IsNullOrEmpty(lyrics) ? (object)DBNull.Value : lyrics;

                        cmd.ExecuteNonQuery();
                    }

                    lblSongMsg.Text = "✅ Đăng bài hát mới thành công!";
                    lblSongMsg.ForeColor = System.Drawing.Color.MediumSeaGreen;
                }
                else
                {
                    // === CẬP NHẬT / SỬA BÀI HÁT ===
                    int songId = int.Parse(hfEditSongId.Value);
                    string oldAudioPath = null;
                    string oldCoverPath = null;

                    // Nếu có thay đổi file nhạc hoặc ảnh bìa, lấy thông tin file cũ để xóa trên ổ cứng
                    if (newAudioPath != null || newCoverPath != null)
                    {
                        using (SqlCommand cmdGetOld = new SqlCommand("SELECT path, image FROM songs WHERE id = @id", conn))
                        {
                            cmdGetOld.Parameters.Add("@id", SqlDbType.Int).Value = songId;
                            using (SqlDataReader r = cmdGetOld.ExecuteReader())
                            {
                                if (r.Read())
                                {
                                    if (r["path"] != DBNull.Value) oldAudioPath = r["path"].ToString();
                                    if (r["image"] != DBNull.Value) oldCoverPath = r["image"].ToString();
                                }
                            }
                        }
                    }

                    string query = "UPDATE songs SET title = @title, artist_id = @artist_id, lyrics = @lyrics, updated_at = GETDATE()";
                    if (newAudioPath != null)
                    {
                        query += ", path = @path";
                    }
                    if (newCoverPath != null)
                    {
                        query += ", image = @image";
                    }
                    query += " WHERE id = @id";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.Add("@title", SqlDbType.NVarChar, 200).Value = title;
                        cmd.Parameters.Add("@artist_id", SqlDbType.Int).Value = int.Parse(artistId);
                        cmd.Parameters.Add("@lyrics", SqlDbType.NVarChar, -1).Value = string.IsNullOrEmpty(lyrics) ? (object)DBNull.Value : lyrics;
                        cmd.Parameters.Add("@id", SqlDbType.Int).Value = songId;

                        if (newAudioPath != null)
                        {
                            cmd.Parameters.Add("@path", SqlDbType.NVarChar, 255).Value = newAudioPath;
                        }
                        if (newCoverPath != null)
                        {
                            cmd.Parameters.Add("@image", SqlDbType.NVarChar, 255).Value = newCoverPath;
                        }

                        cmd.ExecuteNonQuery();
                    }

                    // TỰ ĐỘNG XÓA FILE NHẠC CŨ TRÊN Ổ CỨNG (dùng helper class)
                    if (newAudioPath != null && !string.IsNullOrEmpty(oldAudioPath))
                    {
                        SongHelper.DeletePhysicalFile(oldAudioPath);
                    }

                    // TỰ ĐỘNG XÓA ẢNH BÌA CŨ TRÊN Ổ CỨNG (dùng helper class)
                    if (newCoverPath != null && !string.IsNullOrEmpty(oldCoverPath))
                    {
                        SongHelper.DeletePhysicalFile(oldCoverPath);
                    }

                    lblSongMsg.Text = "✅ Cập nhật bài hát thành công! (Đã tự động giải phóng file cũ trên ổ cứng)";
                    lblSongMsg.ForeColor = System.Drawing.Color.MediumSeaGreen;
                }
            }

            ResetSongForm();
            RefreshAllData();
        }

        protected void rptSongs_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            hfActiveTab.Value = "songs";

            if (e.CommandName == "EditSong")
            {
                int songId = Convert.ToInt32(e.CommandArgument);

                using (SqlConnection conn = new SqlConnection(connString))
                {
                    conn.Open();
                    string query = @"
                        SELECT 
                            s.title, 
                            s.artist_id, 
                            s.path, 
                            s.lyrics,
                            s.image AS song_cover,
                            a.name AS artist_name,
                            a.image AS artist_image
                        FROM songs s
                        LEFT JOIN artists a ON s.artist_id = a.id
                        WHERE s.id = @id";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.Add("@id", SqlDbType.Int).Value = songId;
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                string title = reader["title"].ToString();
                                string artistId = reader["artist_id"] != DBNull.Value ? reader["artist_id"].ToString() : "";
                                string path = reader["path"].ToString();
                                string songLyrics = reader["lyrics"] != DBNull.Value ? reader["lyrics"].ToString() : "";
                                string songCover = reader["song_cover"] != DBNull.Value ? reader["song_cover"].ToString() : "";
                                string artistImage = reader["artist_image"] != DBNull.Value ? reader["artist_image"].ToString() : "Uploads/Images/default-artist.jpg";
                                string artistName = reader["artist_name"] != DBNull.Value ? reader["artist_name"].ToString() : "Chưa rõ";

                                hfEditSongId.Value = songId.ToString();
                                txtSongTitle.Text = title;
                                txtSongLyrics.Text = songLyrics;
                                if (!string.IsNullOrEmpty(artistId))
                                {
                                    ddlSongArtist.SelectedValue = artistId;
                                }

                                litSongFormTitle.Text = "✏️ Chỉnh Sửa Bài Hát: " + title;
                                btnUploadSong.Text = "💾 Cập Nhật Bài Hát";
                                btnCancelSongEdit.Visible = true;

                                // Preview ảnh bìa
                                pnlSongCurrentCover.Visible = true;
                                if (!string.IsNullOrEmpty(songCover))
                                {
                                    imgSongCurrentCover.ImageUrl = songCover;
                                    litSongCoverSource.Text = "Ảnh bìa riêng của bài hát";
                                }
                                else
                                {
                                    imgSongCurrentCover.ImageUrl = !string.IsNullOrEmpty(artistImage) ? artistImage : "Uploads/Images/default-artist.jpg";
                                    litSongCoverSource.Text = "Đang lấy ảnh đại diện của ca sĩ (" + artistName + ")";
                                }

                                // Thông tin file audio hiện tại
                                lblCurrentAudioNote.Visible = true;
                                lblCurrentAudioNote.Text = "🎵 File hiện tại: " + Path.GetFileName(path) + " (để trống nếu không đổi)";
                                litSongAudioLabel.Text = "Thay đổi file nhạc (.mp3):";

                                lblSongMsg.Visible = false;
                            }
                        }
                    }
                }
            }
            else if (e.CommandName == "DeleteSong")
            {
                int songId = Convert.ToInt32(e.CommandArgument);

                // Dùng helper class dùng chung thay vì logic riêng bị trùng lặp
                SongHelper.DeleteSongById(songId);

                lblSongMsg.Visible = true;
                lblSongMsg.Text = "✅ Đã xóa bài hát thành công!";
                lblSongMsg.ForeColor = System.Drawing.Color.MediumSeaGreen;

                ResetSongForm();
                RefreshAllData();
            }
        }

        protected void btnCancelSongEdit_Click(object sender, EventArgs e)
        {
            ResetSongForm();
            lblSongMsg.Visible = false;
            hfActiveTab.Value = "songs";
        }

        private void ResetSongForm()
        {
            hfEditSongId.Value = "";
            txtSongTitle.Text = "";
            txtSongLyrics.Text = "";
            if (ddlSongArtist.Items.Count > 0)
            {
                ddlSongArtist.SelectedIndex = 0;
            }
            litSongFormTitle.Text = "📤 Đăng Tải Bài Hát Mới";
            btnUploadSong.Text = "📤 Tải Lên Bài Hát";
            btnCancelSongEdit.Visible = false;
            pnlSongCurrentCover.Visible = false;
            lblCurrentAudioNote.Visible = false;
            litSongAudioLabel.Text = "Tệp nhạc (.mp3) (*):";
        }
        #endregion

        #region CHỨC NĂNG: DỌN DẸP FILE DƯ THỪA TRÊN Ổ CỨNG (CHỈ CHẠY KHI BẤM NÚT)
        /// <summary>
        /// Quét toàn bộ ổ cứng và xóa bỏ tất cả các file âm thanh và ảnh mồ côi/dư thừa không còn nằm trong Database.
        /// ĐÃ TỐI ƯU: Chỉ chạy khi user bấm nút "Dọn Rác" thay vì mỗi lần load trang.
        /// </summary>
        private int CleanRedundantFiles()
        {
            int deletedCount = 0;
            try
            {
                HashSet<string> activeAudioFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                HashSet<string> activeImageFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                using (SqlConnection conn = new SqlConnection(connString))
                {
                    conn.Open();

                    // 1. Quét danh sách file đang dùng trong bảng songs
                    using (SqlCommand cmd = new SqlCommand("SELECT path, image FROM songs", conn))
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            if (reader["path"] != DBNull.Value)
                            {
                                string p = reader["path"].ToString().Trim();
                                if (!string.IsNullOrEmpty(p))
                                {
                                    activeAudioFiles.Add(Path.GetFileName(p));
                                }
                            }

                            if (reader["image"] != DBNull.Value)
                            {
                                string img = reader["image"].ToString().Trim();
                                if (!string.IsNullOrEmpty(img))
                                {
                                    activeImageFiles.Add(Path.GetFileName(img));
                                }
                            }
                        }
                    }

                    // 2. Quét danh sách ảnh đang dùng trong bảng artists
                    using (SqlCommand cmd = new SqlCommand("SELECT image FROM artists", conn))
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            if (reader["image"] != DBNull.Value)
                            {
                                string img = reader["image"].ToString().Trim();
                                if (!string.IsNullOrEmpty(img))
                                {
                                    activeImageFiles.Add(Path.GetFileName(img));
                                }
                            }
                        }
                    }
                }

                // 3. Quét và dọn dẹp thư mục Uploads/Audio/
                string audioDir = Server.MapPath("~/Uploads/Audio/");
                if (Directory.Exists(audioDir))
                {
                    string[] audioFiles = Directory.GetFiles(audioDir);
                    foreach (string file in audioFiles)
                    {
                        string fileName = Path.GetFileName(file);
                        if (fileName.StartsWith(".")) continue;

                        // Nếu file MP3 trên ổ cứng không có trong database -> Tự động xóa vĩnh viễn
                        if (!activeAudioFiles.Contains(fileName))
                        {
                            try
                            {
                                File.Delete(file);
                                deletedCount++;
                            }
                            catch { }
                        }
                    }
                }

                // 4. Quét và dọn dẹp thư mục Uploads/Images/
                string imageDir = Server.MapPath("~/Uploads/Images/");
                if (Directory.Exists(imageDir))
                {
                    string[] imageFiles = Directory.GetFiles(imageDir);
                    foreach (string file in imageFiles)
                    {
                        string fileName = Path.GetFileName(file);

                        // Giữ lại ảnh mặc định và cấu hình hệ thống
                        if (fileName.Equals("default-artist.jpg", StringComparison.OrdinalIgnoreCase) ||
                            fileName.Equals("web.config", StringComparison.OrdinalIgnoreCase) ||
                            fileName.StartsWith("."))
                        {
                            continue;
                        }

                        // Nếu ảnh trên ổ cứng không còn gắn với ca sĩ hay bài hát nào -> Tự động xóa vĩnh viễn
                        if (!activeImageFiles.Contains(fileName))
                        {
                            try
                            {
                                File.Delete(file);
                                deletedCount++;
                            }
                            catch { }
                        }
                    }
                }
            }
            catch
            {
                // Đảm bảo chạy êm ái ngầm
            }

            return deletedCount;
        }
        #endregion
    }
}
