using System;
using System.Data;
using System.Windows.Forms;
using Oracle.ManagedDataAccess.Client;
namespace DoAnBMCSDL_TURC
{
    public partial class Login : Form
    {
        public Login()
        {
            InitializeComponent();
            CenterToScreen();
        }

        private void Login_Load(object sender, EventArgs e)
        {
            // Focus vào textbox username khi form load
            txtUsername.Focus();

            // Test data cho developer
            txtUsername.Text = "999"; // Admin account
            txtPassword.Text = "Admin@123";

            // Gán sự kiện
            btnLogin.Click += BtnLogin_Click;
            btnExit.Click += BtnExit_Click;
            chkShowPassword.CheckedChanged += ChkShowPassword_CheckedChanged;
            txtPassword.KeyPress += TxtPassword_KeyPress;
            txtUsername.KeyPress += TxtUsername_KeyPress;
        }

        private void BtnLogin_Click(object sender, EventArgs e)
        {
            PerformLogin();
        }

        private void BtnExit_Click(object sender, EventArgs e)
        {
            Application.Exit();
        }

        private void TxtPassword_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar == (char)Keys.Enter)
            {
                PerformLogin();
            }
        }

        private void ChkShowPassword_CheckedChanged(object sender, EventArgs e)
        {
            txtPassword.UseSystemPasswordChar = !chkShowPassword.Checked;
        }

        private void TxtUsername_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar == (char)Keys.Enter)
            {
                txtPassword.Focus();
            }
        }

        private void PerformLogin()
        {
            // Validate input
            if (string.IsNullOrWhiteSpace(txtUsername.Text))
            {
                MessageBox.Show("Vui lòng nhập mã nhân viên!", "Thông báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtUsername.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(txtPassword.Text))
            {
                MessageBox.Show("Vui lòng nhập mật khẩu!", "Thông báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtPassword.Focus();
                return;
            }

            // Hiển thị loading
            this.Cursor = Cursors.WaitCursor;
            btnLogin.Enabled = false;
            btnLogin.Text = "ĐANG XỬ LÝ...";

            try
            {
                // Cấu hình kết nối database (sửa theo cấu hình của bạn)
                string host = "localhost";
                string port = "1521";
                string sid = "XE";

                Database.Set_Database(host, port, sid, "BM_USER", "Secure123#");

                if (!Database.Connect())
                {
                    MessageBox.Show("Không thể kết nối database!", "Lỗi",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                // Kiểm tra đăng nhập với stored procedure LOGIN_NV
                string loginResult = CheckLoginNV(txtUsername.Text.Trim(), txtPassword.Text);

                if (loginResult.StartsWith("SUCCESS"))
                {
                    // Parse thông tin từ kết quả
                    string[] parts = loginResult.Split('|');
                    if (parts.Length >= 3)
                    {
                        string maNV = txtUsername.Text.Trim();
                        string tenNV = parts[2];

                        // Lấy vai trò từ database
                        string vaiTro = MainMenu.GetUserRole(maNV);
                        bool isAdmin = (vaiTro == "ADMIN");

                        // Hiển thị thông báo thành công
                        MessageBox.Show($"Đăng nhập thành công!\nXin chào {tenNV} - {vaiTro}",
                            "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);

                        // Mở Main Menu
                        this.Hide();
                        MainMenu mainForm = new MainMenu(maNV, tenNV, vaiTro, isAdmin);
                        mainForm.FormClosed += (s, args) =>
                        {
                            Database.Close_Connect();
                            this.Close();
                        };
                        mainForm.Show();
                    }
                    else
                    {
                        MessageBox.Show("Định dạng phản hồi đăng nhập không hợp lệ!", "Lỗi",
                            MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
                else
                {
                    string errorMessage = GetLoginErrorMessage(loginResult);
                    MessageBox.Show(errorMessage, "Đăng nhập thất bại",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    txtPassword.Clear();
                    txtPassword.Focus();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi đăng nhập:\n{ex.Message}",
                    "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                this.Cursor = Cursors.Default;
                btnLogin.Enabled = true;
                btnLogin.Text = "ĐĂNG NHẬP";
            }
        }

      
private string CheckLoginNV(string maNV, string password)
        {
            try
            {
                using (OracleCommand cmd = new OracleCommand("LOGIN_NV", Database.Con))
                {
                    cmd.CommandType = CommandType.StoredProcedure;

                    cmd.Parameters.Add("p_manv", OracleDbType.Varchar2).Value = maNV;
                    cmd.Parameters.Add("p_password", OracleDbType.Varchar2).Value = password;
                    cmd.Parameters.Add("result", OracleDbType.Varchar2, 200).Direction = ParameterDirection.ReturnValue;

                    cmd.ExecuteNonQuery();

                    return cmd.Parameters["result"].Value?.ToString() ?? "LOGIN_ERROR";
                }
            }
            catch (OracleException ex)
            {
                if (ex.Message.Contains("no data found"))
                {
                    return "USER_NOT_FOUND";
                }
                else if (ex.Message.Contains("invalid password"))
                {
                    return "INVALID_PASSWORD";
                }
                else
                {
                    return $"ORACLE_ERROR: {ex.Message}";
                }
            }
            catch (Exception ex)
            {
                return $"ERROR: {ex.Message}";
            }
        }

        private string GetLoginErrorMessage(string loginResult)
        {
            switch (loginResult)
            {
                case "USER_NOT_FOUND":
                    return "Mã nhân viên không tồn tại!";
                case "INVALID_PASSWORD":
                    return "Mật khẩu không đúng!";
                case "ACCOUNT_LOCKED":
                    return "Tài khoản đã bị khóa!";
                case "TOO_MANY_FAILED_ATTEMPTS":
                    return "Quá nhiều lần đăng nhập sai. Tài khoản tạm khóa!";
                default:
                    if (loginResult.StartsWith("SUCCESS"))
                        return "Đăng nhập thành công!";
                    else if (loginResult.Contains("ERROR"))
                        return $"Lỗi hệ thống: {loginResult}";
                    else
                        return $"Đăng nhập thất bại: {loginResult}";
            }
        }

        private void Login_Load_1(object sender, EventArgs e)
        {
            // Có thể để test account khác
            // txtUsername.Text = "1"; // Staff account
            // txtPassword.Text = "Staff@123";
        }

        private void btnLogin_Click_1(object sender, EventArgs e)
        {
             MainMenu main = new MainMenu();
            main.Show();
        }

        private void Login_Load_2(object sender, EventArgs e)
        {
            txtUsername.Focus();
            txtUsername.Text = "BM_USER";
            txtPassword.Text = "Secure123#";
        }
    }
}