using System;
using System.Data;
using System.Windows.Forms;

using Oracle.ManagedDataAccess.Client;

namespace DoAnBMCSDL_TURC
{
    public class Database
    {
        public static string ConnectionString;
        public static OracleConnection Con { get; private set; }
        public static string Host { get; set; }
        public static string Port { get; set; }
        public static string Sid { get; set; }
        public static string User { get; set; }
        public static string Pass { get; set; }

        public static void Set_Database(string host, string port, string sid, string user, string pass)
        {
            Con = new OracleConnection();
            Con.ConnectionString = "Data Source=(DESCRIPTION=(ADDRESS=(PROTOCOL=TCP)(HOST=" + host + ")(PORT=" + port + "))(CONNECT_DATA=(SERVICE_NAME=" + sid + ")));User Id=" + user + ";Password=" + pass + ";";
            ConnectionString = Con.ConnectionString; // THÊM DÒNG NÀY
        }

        public static void Set_Database(string user, string pass)
        {
            User = user;
            Pass = pass;
        }

        public static bool Connect()
        {
            try
            {
                string connectionString = $"Data Source=(DESCRIPTION=(ADDRESS=(PROTOCOL=TCP)(HOST={Host})(PORT={Port}))(CONNECT_DATA=(SERVICE_NAME={Sid})));User Id={User};Password={Pass};";
                if (User.Trim().Equals("SYS", StringComparison.OrdinalIgnoreCase))
                {
                    connectionString += "DBA Privilege=SYSDBA;";
                }

                if (Con != null && Con.State != ConnectionState.Closed)
                {
                    Con.Close();
                    Con.Dispose();
                }

                Con = new OracleConnection(connectionString);
                Con.Open();

                // Test connection với simple query
                using (OracleCommand testCmd = new OracleCommand("SELECT 1 FROM DUAL", Con))
                {
                    testCmd.ExecuteScalar();
                }

                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi kết nối cơ sở dữ liệu: " + ex.Message);
                return false;
            }
        }

        public static bool ConncetSYS()
        {
            string sysUser = User;
            string sysPass = Pass;

            if (!sysUser.Trim().Equals("SYS", StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show("Chức năng tạo người dùng chỉ cho phép kết nối bằng tài khoản SYS!", "Cảnh báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            try
            {
                string connectionString = $"Data Source=(DESCRIPTION=(ADDRESS=(PROTOCOL=TCP)(HOST={Host})(PORT={Port}))(CONNECT_DATA=(SERVICE_NAME={Sid})));User Id={sysUser};Password={sysPass};DBA Privilege=SYSDBA;";

                if (Con != null && Con.State != ConnectionState.Closed)
                {
                    Con.Close();
                    Con.Dispose();
                }

                Con = new OracleConnection(connectionString);
                Con.Open();
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi kết nối SYS. Vui lòng kiểm tra mật khẩu SYS và thông số kết nối.\n" + ex.Message);
                return false;
            }
        }

        public static OracleConnection Get_Connect()
        {
            return Con;
        }

        public static void Close_Connect()
        {
            if (Con != null && Con.State != ConnectionState.Closed)
            {
                Con.Close();
                Con.Dispose();
                Con = null;
            }
        }

        // Hàm kiểm tra đăng nhập (giữ lại cho tương thích)
        public static bool TestLogin(
            string username,
            string password,
            out string errorMessage,
            out string tenNV,
            out string maQuyen,
            out string tenQuyen,
            out bool isQuanLy)
        {
            errorMessage = "";
            tenNV = "";
            maQuyen = "";
            tenQuyen = "";
            isQuanLy = false;

            try
            {
                // Kiểm tra với stored procedure LOGIN_NV
                using (OracleCommand cmd = new OracleCommand("LOGIN_NV", Con))
                {
                    cmd.CommandType = CommandType.StoredProcedure;

                    cmd.Parameters.Add("p_manv", OracleDbType.Varchar2).Value = username;
                    cmd.Parameters.Add("p_password", OracleDbType.Varchar2).Value = password;
                    cmd.Parameters.Add("result", OracleDbType.Varchar2, 200).Direction = ParameterDirection.ReturnValue;

                    cmd.ExecuteNonQuery();

                    string result = cmd.Parameters["result"].Value?.ToString() ?? "";

                    if (result.StartsWith("SUCCESS"))
                    {
                        string[] parts = result.Split('|');
                        if (parts.Length >= 3)
                        {
                            tenNV = parts[2];
                            maQuyen = parts[1];
                            tenQuyen = (maQuyen == "999") ? "ADMIN" : "STAFF";
                            isQuanLy = (maQuyen == "999");
                            return true;
                        }
                    }

                    errorMessage = GetLoginErrorMessage(result);
                    return false;
                }
            }
            catch (Exception ex)
            {
                errorMessage = $"Lỗi hệ thống: {ex.Message}";
                return false;
            }
        }

        private static string GetLoginErrorMessage(string loginResult)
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
                    return "Quá nhiều lần đăng nhập sai!";
                default:
                    return $"Lỗi đăng nhập: {loginResult}";
            }
        }

        public Database() { }

        public Database(string host, string port, string sid, string user, string pass)
        {
            Host = host; Port = port; Sid = sid; User = user; Pass = pass;
        }

        public bool Ketnoi()
        {
            string conString = "Data Source=" + Host + ":" + Port + "/" + Sid + ";" +
                               "User Id=" + User + ";Password=" + Pass + ";";

            if (User.Trim().Equals("SYS", StringComparison.OrdinalIgnoreCase))
            {
                conString += "DBA Privilege=SYSDBA;";
            }

            Con = new OracleConnection(conString);
            try
            {
                if (Con.State == ConnectionState.Closed)
                    Con.Open();
                MessageBox.Show("Kết nối thành công!", "Thông báo");
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Kết nối thất bại! " + ex.Message, "Lỗi");
                return false;
            }
        }
    }
}