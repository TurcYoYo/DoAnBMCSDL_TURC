using DoAnBMCSDL_TURC;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace DoAnBMCSDL_TURC
{
    public partial class Login : Form
    {
        public Login()
        {
            InitializeComponent();
            CenterToScreen();
            txtPass.UseSystemPasswordChar = !cb_pass.Checked;
        }
        private void btnLogin_Click(object sender, EventArgs e)
        {
            string host = txtHost.Text;
            string port = txtPort.Text;
            string sid = txtSid.Text;
            string user = txtUser.Text;
            string pass = txtPass.Text;

            if (Check_Textbox(host, port, sid, user, pass))
            {
                Database.Set_Database(host, port, sid, user, pass);
                if (Database.Connect())
                {
                    MessageBox.Show("Đăng nhập thành công");
                    new MainMenu().Show();
                    //this.Hide();
                }
            }
            else
            {
                Check_Status(user);
                return;
            }
        }

        bool Check_Textbox(string host, string port, string sid, string user, string pass)
        {
            if (string.IsNullOrEmpty(host) || string.IsNullOrEmpty(port) || string.IsNullOrEmpty(sid) || string.IsNullOrEmpty(user) || string.IsNullOrEmpty(pass))
            {
                MessageBox.Show("Vui lòng điền đầy đủ thông tin đăng nhập (Host, Port, SID, User, Password).");
                return false;
            }
            return true;
        }
        void Check_Status(string user)
        {
            // Hàm này được gọi khi Check_Textbox() trả về false (theo code trong hình), 
            // hoặc có thể được sử dụng để hiển thị thông báo lỗi đăng nhập.

            // Nếu bạn muốn xử lý lỗi kết nối thất bại:
            // Thường sẽ kiểm tra trạng thái kết nối Database.conn.State. 
            // Nếu không, chỉ hiển thị thông báo chung.

            MessageBox.Show("Đăng nhập thất bại. Vui lòng kiểm tra lại thông tin kết nối và tài khoản.");
        }


        private void Login_Load(object sender, EventArgs e)
        {
            txtHost.Text = "26.85.209.147";
            txtPort.Text = "1521";
            txtSid.Text = "orcl";
            txtUser.Text = "BM_USER";
            txtPass.Text = "Secure123#";
        }

        private void btnPhanQuyen_Click(object sender, EventArgs e)
        {
            //string host = txtHost.Text;
            //string port = txtPort.Text;
            //string sid = txtSid.Text;
            //string user = txtUser.Text;
            //string pass = txtPass.Text;
            //// Gán đầy đủ giá trị
            //Database.Set_Database(host, port, sid, user, pass);

            //// ConncetSYS() sẽ sử dụng User và Pass vừa gán
            //if (Database.ConncetSYS())
            //{
            //    new frmPhanQuyen().Show();
            //}

        }

        private void cb_pass_CheckedChanged(object sender, EventArgs e)
        {
            txtPass.UseSystemPasswordChar = !cb_pass.Checked;
        }
    }
}
