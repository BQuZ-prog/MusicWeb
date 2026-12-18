using System;
using System.Configuration;
using System.Data.SqlClient;
using System.Web;

namespace MusicApp
{
    public class IncreasePlayCount : IHttpHandler
    {
        public void ProcessRequest(HttpContext context)
        {
            context.Response.ContentType = "application/json; charset=utf-8";
            string songIdStr = context.Request["songId"];
            int songId;

            if (int.TryParse(songIdStr, out songId) && songId > 0)
            {
                string connString = ConfigurationManager.ConnectionStrings["MusicDBConn"].ConnectionString;
                try
                {
                    using (SqlConnection conn = new SqlConnection(connString))
                    {
                        conn.Open();
                        string query = @"
                            UPDATE songs 
                            SET play_count = ISNULL(play_count, 0) + 1 
                            OUTPUT INSERTED.play_count
                            WHERE id = @songId";

                        using (SqlCommand cmd = new SqlCommand(query, conn))
                        {
                            cmd.Parameters.AddWithValue("@songId", songId);
                            object newCount = cmd.ExecuteScalar();
                            if (newCount != null)
                            {
                                context.Response.Write(string.Format("{{\"success\":true,\"songId\":{0},\"play_count\":{1}}}", songId, newCount));
                                return;
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    context.Response.Write(string.Format("{{\"success\":false,\"message\":\"{0}\"}}", ex.Message.Replace("\"", "'")));
                    return;
                }
            }

            context.Response.Write("{\"success\":false,\"message\":\"Invalid songId\"}");
        }

        public bool IsReusable
        {
            get { return false; }
        }
    }
}
