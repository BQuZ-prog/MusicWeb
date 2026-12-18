using System;
using System.Configuration;
using System.Data.SqlClient;
using System.IO;
using System.Web;

namespace MusicApp.Helpers
{
    /// <summary>
    /// Lớp tiện ích dùng chung cho các thao tác trên file vật lý và bài hát.
    /// Gộp logic từ Default.aspx.cs và Manage.aspx.cs để tránh trùng lặp code.
    /// </summary>
    public static class SongHelper
    {
        private static string ConnString
        {
            get { return ConfigurationManager.ConnectionStrings["MusicDBConn"].ConnectionString; }
        }

        /// <summary>
        /// Xóa file vật lý an toàn khỏi ổ cứng.
        /// Không xóa file mặc định (default-artist.jpg) hoặc đường dẫn URL ngoài.
        /// </summary>
        public static void DeletePhysicalFile(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath)) return;

            // Tuyệt đối không xóa file mặc định hoặc đường dẫn URL ngoài
            if (filePath.IndexOf("default-artist.jpg", StringComparison.OrdinalIgnoreCase) >= 0) return;
            if (filePath.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                filePath.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) return;

            try
            {
                string physicalPath;
                if (Path.IsPathRooted(filePath))
                {
                    physicalPath = filePath;
                }
                else
                {
                    string cleanRelPath = filePath.TrimStart('~', '/', '\\');
                    physicalPath = HttpContext.Current.Server.MapPath("~/" + cleanRelPath);
                }

                if (File.Exists(physicalPath))
                {
                    File.Delete(physicalPath);
                }
            }
            catch
            {
                // Chạy ngầm an toàn, không ngắt ứng dụng
            }
        }

        /// <summary>
        /// Xóa bài hát theo ID: xóa file nhạc + ảnh bìa riêng trên ổ cứng, rồi xóa record trong DB.
        /// Dùng chung cho cả Default.aspx và Manage.aspx.
        /// </summary>
        public static void DeleteSongById(int songId)
        {
            using (SqlConnection conn = new SqlConnection(ConnString))
            {
                conn.Open();

                // Lấy đường dẫn file nhạc và ảnh riêng để dọn dẹp
                string filePath = "";
                string coverPath = "";

                using (SqlCommand cmdGet = new SqlCommand("SELECT path, image FROM songs WHERE id = @id", conn))
                {
                    cmdGet.Parameters.Add("@id", System.Data.SqlDbType.Int).Value = songId;
                    using (SqlDataReader r = cmdGet.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            if (r["path"] != DBNull.Value) filePath = r["path"].ToString();
                            if (r["image"] != DBNull.Value) coverPath = r["image"].ToString();
                        }
                    }
                }

                // Xóa bản ghi trong Database
                using (SqlCommand cmdDel = new SqlCommand("DELETE FROM songs WHERE id = @id", conn))
                {
                    cmdDel.Parameters.Add("@id", System.Data.SqlDbType.Int).Value = songId;
                    cmdDel.ExecuteNonQuery();
                }

                // Tự động xóa file nhạc và ảnh bìa riêng trên ổ cứng
                DeletePhysicalFile(filePath);
                DeletePhysicalFile(coverPath);
            }
        }
    }
}
