using System;
using System.Data;
using System.Windows.Forms;
using Oracle.ManagedDataAccess.Client;
namespace DoAnBMCSDL_TURC
{
    public partial class MainMenu : Form
    {
        // Thông tin session
        public string MaNV { get; set; }
        public string TenNV { get; set; }
        public string VaiTro { get; set; }
        public bool IsAdmin { get; set; }

        public MainMenu()
        {
            InitializeComponent();
        }

        public MainMenu(string maNV, string tenNV, string vaiTro, bool isAdmin)
        {
            InitializeComponent();
            MaNV = maNV;
            TenNV = tenNV;
            VaiTro = vaiTro;
            IsAdmin = isAdmin;
        }

        private void MainMenu_Load(object sender, EventArgs e)
        {
            // Hiển thị thông tin người dùng
            lblName.Text = TenNV;
            lblRole.Text = VaiTro;

            // Kiểm tra quyền và ẩn/hiện các form tương ứng
            CheckPermissions();

            // Đặt màu theo vai trò
            if (IsAdmin)
            {
                lblRole.ForeColor = System.Drawing.Color.FromArgb(241, 196, 15); // Vàng
                panel1.BackColor = System.Drawing.Color.FromArgb(44, 62, 80); // Xanh đậm
            }
            else
            {
                lblRole.ForeColor = System.Drawing.Color.LightGray;
            }
        }

        private void CheckPermissions()
        {
            // Form 3: Quản lý đơn hàng - Cả ADMIN và STAFF đều được
            btnQuanLyDonHang.Enabled = true;

            // Form 4: Quản lý nhân viên - Chỉ ADMIN được full quyền, STAFF chỉ xem
            btnQuanLyNhanVien.Enabled = true;

            // Form 5: Giám sát & Audit - Chỉ ADMIN
            btnGiamSatAudit.Enabled = IsAdmin;

            if (!IsAdmin)
            {
                btnGiamSatAudit.BackColor = System.Drawing.Color.Gray;
                btnGiamSatAudit.Text += " (Chỉ ADMIN)";
            }
        }

        private void btnQuanLyDonHang_Click(object sender, EventArgs e)
        {
            try
            {
                // SỬA: Sử dụng Database.Con - nó sẽ tự động mở kết nối nếu cần
                if (Database.Con == null || Database.Con.State != ConnectionState.Open)
                {
                    // Thử kiểm tra kết nối
                    if (Database.Con==null)
                    {
                        MessageBox.Show("Mất kết nối database. Vui lòng đăng nhập lại!", "Lỗi",
                            MessageBoxButtons.OK, MessageBoxIcon.Error);

                        // Quay lại màn hình đăng nhập
                        Database.Close_Connect();
                        Login loginForm = new Login();
                        loginForm.Show();
                        this.Close();
                        return;
                    }
                }

                // Mở form Quản lý đơn hàng
                QuanLyDonHang_THanhToan formDonHang = new QuanLyDonHang_THanhToan(Convert.ToInt32(MaNV), VaiTro);
                formDonHang.Show();

                // Log hành động
                LogAction("OPEN_FORM", "QUANLYDONHANG", null);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi mở form Quản lý đơn hàng: {ex.Message}", "Lỗi",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnQuanLyNhanVien_Click(object sender, EventArgs e)
        {
            try
            {
                if (Database.Con == null || Database.Con.State != ConnectionState.Open)
                {
                    MessageBox.Show("Mất kết nối database. Vui lòng đăng nhập lại!", "Lỗi",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                // Mở form Quản lý nhân viên
                QuanLyNhanVien formNhanVien = new QuanLyNhanVien(Convert.ToInt32(MaNV), VaiTro);
                formNhanVien.Show();

                LogAction("OPEN_FORM", "QUANLYNHANVIEN", null);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi mở form Quản lý nhân viên: {ex.Message}", "Lỗi",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnGiamSatAudit_Click(object sender, EventArgs e)
        {
            try
            {
                if (Database.Con == null || Database.Con.State != ConnectionState.Open)
                {
                    MessageBox.Show("Mất kết nối database. Vui lòng đăng nhập lại!", "Lỗi",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                // Kiểm tra quyền ADMIN
                if (!IsAdmin)
                {
                    MessageBox.Show("Chỉ ADMIN mới được truy cập chức năng Giám sát & Audit!", "Lỗi quyền",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // Mở form Giám sát Audit
                GiamSatAudit formAudit = new GiamSatAudit(Convert.ToInt32(MaNV));
                formAudit.Show();

                LogAction("OPEN_FORM", "GIAMSATAUDIT", null);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi mở form Giám sát & Audit: {ex.Message}", "Lỗi",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnLogout_Click(object sender, EventArgs e)
        {
            DialogResult result = MessageBox.Show("Bạn có chắc chắn muốn đăng xuất?", "Xác nhận đăng xuất",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            if (result == DialogResult.Yes)
            {
                // Log hành động đăng xuất
                LogAction("LOGOUT", "MAINMENU", null);

                // Đóng kết nối database
                Database.Close_Connect();

                // Mở lại form đăng nhập
                Login loginForm = new Login();
                loginForm.Show();

                // Đóng form hiện tại
                this.Close();
            }
        }

        private void LogAction(string action, string tableName, int? recordId)
        {
            try
            {
                if (Database.Con.State == ConnectionState.Open)
                {
                    string query = @"
                INSERT INTO AUDIT_LOG (USERNAME, ACTION, TABLE_NAME, RECORD_ID, IP_ADDRESS)
                VALUES (:username, :action, :tableName, :recordId, 
                       (SELECT SYS_CONTEXT('USERENV', 'IP_ADDRESS') FROM DUAL))";

                    using (OracleCommand cmd = new OracleCommand(query, Database.Con))
                    {
                        cmd.Parameters.Add("username", OracleDbType.Varchar2).Value =
                            VaiTro == "ADMIN" ? $"ADMIN_{MaNV}" : $"NV_{MaNV}";
                        cmd.Parameters.Add("action", OracleDbType.Varchar2).Value = action;
                        cmd.Parameters.Add("tableName", OracleDbType.Varchar2).Value = tableName;

                        if (recordId.HasValue)
                            cmd.Parameters.Add("recordId", OracleDbType.Int32).Value = recordId.Value;
                        else
                            cmd.Parameters.Add("recordId", OracleDbType.Int32).Value = DBNull.Value;

                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception)
            {
                
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);

            // Nếu đang đóng để đăng xuất thì không cần xử lý thêm
            if (e.CloseReason == CloseReason.UserClosing)
            {
                DialogResult result = MessageBox.Show("Bạn có muốn thoát chương trình?", "Xác nhận thoát",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question);

                if (result == DialogResult.No)
                {
                    e.Cancel = true;
                }
                else
                {
                    // Log hành động thoát chương trình
                    LogAction("EXIT_APPLICATION", "MAINMENU", null);

                    // Đóng kết nối database
                    Database.Close_Connect();
                    Application.Exit();
                }
            }
        }

        // Hàm helper để lấy vai trò từ mã nhân viên
        public static string GetUserRole(string maNV)
        {
            try
            {
                string query = @"
            SELECT 
                CASE 
                    WHEN EXISTS (SELECT 1 FROM PhanQuyenNV pq 
                               JOIN VaiTro vt ON pq.MaVT = vt.MaVT 
                               WHERE pq.MaNV = :maNV AND vt.TenVT = 'ADMIN') 
                    THEN 'ADMIN' 
                    ELSE 'STAFF' 
                END AS VaiTro
            FROM DUAL";

                using (OracleCommand cmd = new OracleCommand(query, Database.Con))
                {
                    cmd.Parameters.Add("maNV", OracleDbType.Varchar2).Value = maNV;
                    object result = cmd.ExecuteScalar();
                    return result?.ToString() ?? "STAFF";
                }
            }
            catch (Exception)
            {
                return "STAFF";
            }
        }
        private Button btnCheckConnection;

      
    }
}