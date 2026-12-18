using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Web;
using System.Web.Script.Serialization;

namespace MusicApp
{
    public class GetLyrics : IHttpHandler
    {
        public void ProcessRequest(HttpContext context)
        {
            context.Response.ContentType = "application/json; charset=utf-8";
            context.Response.Cache.SetNoStore();
            context.Response.Cache.SetCacheability(HttpCacheability.NoCache);
            context.Response.AppendHeader("Cache-Control", "no-cache, no-store, must-revalidate");
            context.Response.AppendHeader("Pragma", "no-cache");
            context.Response.AppendHeader("Expires", "0");

            string songIdStr = context.Request["songId"];
            int songId;

            var serializer = new JavaScriptSerializer();

            if (int.TryParse(songIdStr, out songId) && songId > 0)
            {
                string connString = ConfigurationManager.ConnectionStrings["MusicDBConn"].ConnectionString;
                try
                {
                    using (SqlConnection conn = new SqlConnection(connString))
                    {
                        conn.Open();
                        string query = @"
                            SELECT 
                                s.id, 
                                s.title, 
                                ISNULL(a.name, N'Chưa rõ') AS artist, 
                                ISNULL(s.lyrics, '') AS lyrics,
                                COALESCE(NULLIF(s.image, ''), a.image, 'Uploads/Images/default-artist.jpg') AS cover
                            FROM songs s
                            LEFT JOIN artists a ON s.artist_id = a.id
                            WHERE s.id = @songId";

                        using (SqlCommand cmd = new SqlCommand(query, conn))
                        {
                            cmd.Parameters.AddWithValue("@songId", songId);
                            using (SqlDataReader reader = cmd.ExecuteReader())
                            {
                                if (reader.Read())
                                {
                                    var result = new Dictionary<string, object>
                                    {
                                        { "success", true },
                                        { "songId", Convert.ToInt32(reader["id"]) },
                                        { "title", reader["title"].ToString() },
                                        { "artist", reader["artist"].ToString() },
                                        { "cover", reader["cover"].ToString() },
                                        { "lyrics", reader["lyrics"].ToString() }
                                    };
                                    context.Response.Write(serializer.Serialize(result));
                                    return;
                                }
                            }
                        }
                    }

                    var notFound = new Dictionary<string, object>
                    {
                        { "success", false },
                        { "message", "Không tìm thấy bài hát" }
                    };
                    context.Response.Write(serializer.Serialize(notFound));
                    return;
                }
                catch (Exception ex)
                {
                    var errorResult = new Dictionary<string, object>
                    {
                        { "success", false },
                        { "message", ex.Message }
                    };
                    context.Response.Write(serializer.Serialize(errorResult));
                    return;
                }
            }

            var invalidResult = new Dictionary<string, object>
            {
                { "success", false },
                { "message", "ID bài hát không hợp lệ" }
            };
            context.Response.Write(serializer.Serialize(invalidResult));
        }

        public bool IsReusable
        {
            get { return false; }
        }
    }
}
