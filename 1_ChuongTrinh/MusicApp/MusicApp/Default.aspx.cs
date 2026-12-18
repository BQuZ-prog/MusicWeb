using System;
using System.Data;
using System.Data.SqlClient;
using System.Configuration;
using System.Web.UI.WebControls;
using MusicApp.Helpers;

namespace MusicApp
{
    public partial class Default : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                LoadSongs();
            }
        }

        private void LoadSongs()
        {
            string connString = ConfigurationManager.ConnectionStrings["MusicDBConn"].ConnectionString;
            string keyword = Request.QueryString["q"];

            using (SqlConnection conn = new SqlConnection(connString))
            {
                conn.Open();

                // 1. GỢI Ý BÀI HÁT: Lấy TOP 10 bài hát có lượt nghe nhiều nhất
                string suggestedQuery = @"
                    SELECT TOP 10 
                        s.id,
                        s.title, 
                        s.path, 
                        ISNULL(s.play_count, 0) AS play_count,
                        ISNULL(a.name, N'Chưa rõ') AS artist, 
                        COALESCE(NULLIF(s.image, ''), a.image, 'Uploads/Images/default-artist.jpg') AS cover 
                    FROM songs s 
                    LEFT JOIN artists a ON s.artist_id = a.id";

                if (!string.IsNullOrEmpty(keyword))
                {
                    suggestedQuery += " WHERE (s.title LIKE @keyword OR a.name LIKE @keyword)";
                }

                suggestedQuery += " ORDER BY ISNULL(s.play_count, 0) DESC, s.id DESC";

                using (SqlCommand cmdSuggested = new SqlCommand(suggestedQuery, conn))
                {
                    if (!string.IsNullOrEmpty(keyword))
                    {
                        cmdSuggested.Parameters.Add("@keyword", SqlDbType.NVarChar, 200).Value = "%" + keyword + "%";
                    }

                    using (SqlDataAdapter sda = new SqlDataAdapter(cmdSuggested))
                    {
                        DataTable dtSuggested = new DataTable();
                        sda.Fill(dtSuggested);

                        rptSuggestedSongs.DataSource = dtSuggested;
                        rptSuggestedSongs.DataBind();

                        pnlNoSuggestions.Visible = (dtSuggested.Rows.Count == 0);
                    }
                }

                // 2. TẤT CẢ BÀI HÁT: Hiển thị đầy đủ bài hát dưới danh sách gợi ý
                string allQuery = @"
                    SELECT 
                        s.id,
                        s.title, 
                        s.path, 
                        ISNULL(s.play_count, 0) AS play_count,
                        ISNULL(a.name, N'Chưa rõ') AS artist, 
                        COALESCE(NULLIF(s.image, ''), a.image, 'Uploads/Images/default-artist.jpg') AS cover 
                    FROM songs s 
                    LEFT JOIN artists a ON s.artist_id = a.id";

                if (!string.IsNullOrEmpty(keyword))
                {
                    allQuery += " WHERE (s.title LIKE @keyword OR a.name LIKE @keyword)";
                }

                allQuery += " ORDER BY s.id ASC";

                using (SqlCommand cmdAll = new SqlCommand(allQuery, conn))
                {
                    if (!string.IsNullOrEmpty(keyword))
                    {
                        cmdAll.Parameters.Add("@keyword", SqlDbType.NVarChar, 200).Value = "%" + keyword + "%";
                    }

                    using (SqlDataAdapter sda = new SqlDataAdapter(cmdAll))
                    {
                        DataTable dtAll = new DataTable();
                        sda.Fill(dtAll);

                        rptAllSongs.DataSource = dtAll;
                        rptAllSongs.DataBind();

                        pnlNoSongs.Visible = (dtAll.Rows.Count == 0);
                    }
                }
            }
        }

        // Sự kiện xóa bài hát (dùng chung cho cả 2 Repeater)
        protected void rptSongs_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            if (e.CommandName == "DeleteSong")
            {
                int songId = Convert.ToInt32(e.CommandArgument);

                // Dùng helper class dùng chung thay vì logic riêng bị trùng lặp
                SongHelper.DeleteSongById(songId);

                // Cập nhật lại giao diện sau khi xóa
                LoadSongs();
            }
        }
    }
}