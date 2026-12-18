using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace MusicApp
{
    public partial class Site : System.Web.UI.MasterPage
    {
        protected void Page_Load(object sender, EventArgs e)
        {

        }
        protected void btnSearch_Click(object sender, EventArgs e)
        {
            string keyword = txtSearch.Text.Trim();
            if (!string.IsNullOrEmpty(keyword))
            {
                // Chuyển hướng về trang chủ và truyền từ khóa tìm kiếm lên đường dẫn URL
                Response.Redirect("Default.aspx?q=" + Server.UrlEncode(keyword));
            }
            else
            {
                // Nếu không gõ gì mà bấm tìm kiếm thì tải lại trang chủ bình thường
                Response.Redirect("Default.aspx");
            }
        }
    }
}