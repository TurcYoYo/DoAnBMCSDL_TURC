using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using Oracle.ManagedDataAccess.Client;
using System.IO;

namespace DoAnBMCSDL_TURC
{
    public partial class QuanLyNhanVien : Form
    {
        private OracleConnection connection;
        private int currentAdminId;
        private string currentUserRole;

        public QuanLyNhanVien(int adminId, string userRole)
        {
            InitializeComponent();
            currentAdminId = adminId;
            currentUserRole = userRole;
            lblVaiTro.Text = $"Vai trò: {userRole}";

            // Thiết lập ngày mặc định cho audit log
            if (dtpTuNgay != null)
                dtpTuNgay.Value = DateTime.Now.AddDays(-30);
            if (dtpDenNgay != null)
                dtpDenNgay.Value = DateTime.Now;

            CheckPermissions();
        }

        private void CheckPermissions()
        {
            bool isAdmin = (currentUserRole == "ADMIN");

            btnThemNV.Enabled = isAdmin;
            btnXemLuong.Enabled = isAdmin;
            btnCapNhatLuong.Enabled = isAdmin;
            if (txtLuongMoi != null)
                txtLuongMoi.Enabled = isAdmin;

            if (!isAdmin && tabControl1 != null && tabPage2 != null)
            {
                tabControl1.TabPages.Remove(tabPage2);
            }

            if (!isAdmin)
            {
                lblThongBao.Text = "Chế độ xem: Chỉ xem thông tin cơ bản (không có lương, CMND)";
                lblThongBao.ForeColor = Color.Orange;
            }
        }

        private void QuanLyNhanVien_Load(object sender, EventArgs e)
        {
            try
            {
                connection = Database.Con;

                if (connection == null || connection.State != ConnectionState.Open)
                {
                    MessageBox.Show("Không có kết nối database. Vui lòng đăng nhập lại!", "Lỗi",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    this.Close();
                    return;
                }

                DebugConnection();
                LoadNhanVienData();
                LoadAuditLogData();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi kết nối: {ex.Message}\n\n{ex.StackTrace}", "Lỗi",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void DebugConnection()
        {
            try
            {
                using (OracleCommand cmd = new OracleCommand(
                    "SELECT USER, SYS_CONTEXT('USERENV', 'CURRENT_SCHEMA') FROM DUAL", connection))
                {
                    using (OracleDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            string currentUser = reader.GetString(0);
                            string currentSchema = reader.GetString(1);

                            lblThongBao.Text = $"Connected: {currentUser}@{currentSchema}";

                            // Kiểm tra view có tồn tại không
                            using (OracleCommand checkCmd = new OracleCommand(
                                "SELECT COUNT(*) FROM USER_VIEWS WHERE VIEW_NAME = 'V_NHANVIEN_BASIC'", connection))
                            {
                                int viewExists = Convert.ToInt32(checkCmd.ExecuteScalar());

                                if (viewExists == 0)
                                {
                                    MessageBox.Show(
                                        $"View V_NHANVIEN_BASIC không tồn tại!\n\n" +
                                        $"Current User: {currentUser}\n" +
                                        $"Current Schema: {currentSchema}\n\n" +
                                        $"Vui lòng chạy script Fix_All_Connection_Errors.sql!",
                                        "Lỗi cấu hình",
                                        MessageBoxButtons.OK,
                                        MessageBoxIcon.Error);
                                }
                                else
                                {
                                    lblThongBao.Text = $"✓ Connected: {currentUser}@{currentSchema} - View OK";
                                    lblThongBao.ForeColor = Color.Green;
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                lblThongBao.Text = $"Debug error: {ex.Message}";
                lblThongBao.ForeColor = Color.Red;
            }
        }

        private void LoadNhanVienData()
        {
            try
            {
                // Query trực tiếp từ view (không dùng synonym)
                string query = @"
                    SELECT 
                        MaNV,
                        HoTenNV,
                        DiaChiNV,
                        GioiTinhNV,
                        NgayTao,
                        NguoiTao
                    FROM V_NHANVIEN_BASIC 
                    ORDER BY MaNV";

                OracleDataAdapter adapter = new OracleDataAdapter(query, connection);
                DataTable dt = new DataTable();
                adapter.Fill(dt);

                dgvNhanVien.DataSource = dt;

                // Format columns
                if (dgvNhanVien.Columns.Contains("MaNV"))
                    dgvNhanVien.Columns["MaNV"].HeaderText = "Mã NV";
                if (dgvNhanVien.Columns.Contains("HoTenNV"))
                    dgvNhanVien.Columns["HoTenNV"].HeaderText = "Họ tên";
                if (dgvNhanVien.Columns.Contains("DiaChiNV"))
                    dgvNhanVien.Columns["DiaChiNV"].HeaderText = "Địa chỉ";
                if (dgvNhanVien.Columns.Contains("GioiTinhNV"))
                    dgvNhanVien.Columns["GioiTinhNV"].HeaderText = "Giới tính";
                if (dgvNhanVien.Columns.Contains("NgayTao"))
                    dgvNhanVien.Columns["NgayTao"].HeaderText = "Ngày tạo";
                if (dgvNhanVien.Columns.Contains("NguoiTao"))
                    dgvNhanVien.Columns["NguoiTao"].HeaderText = "Người tạo";

                lblThongBao.Text = $"Đã tải {dt.Rows.Count} nhân viên";
                lblThongBao.ForeColor = Color.Green;
            }
            catch (OracleException oex)
            {
                string errorMsg = "";

                switch (oex.Number)
                {
                    case 1775:
                        errorMsg = "Lỗi ORA-01775: Synonym loop!\n\n" +
                                  "Vui lòng chạy script Fix_All_Connection_Errors.sql";
                        break;
                    case 942:
                        errorMsg = "Lỗi ORA-00942: View không tồn tại!\n\n" +
                                  "View V_NHANVIEN_BASIC chưa được tạo hoặc không có quyền.\n\n" +
                                  "Chạy script: Fix_All_Connection_Errors.sql";
                        break;
                    case 1031:
                        errorMsg = "Lỗi ORA-01031: Không đủ quyền!\n\n" +
                                  "User hiện tại không có quyền SELECT trên view.";
                        break;
                    default:
                        errorMsg = $"Lỗi Oracle #{oex.Number}: {oex.Message}";
                        break;
                }

                MessageBox.Show(errorMsg, "Lỗi tải dữ liệu",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);

                lblThongBao.Text = $"Lỗi: ORA-{oex.Number}";
                lblThongBao.ForeColor = Color.Red;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi: {ex.Message}\n\n{ex.StackTrace}", "Lỗi",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);

                lblThongBao.Text = "Lỗi tải dữ liệu";
                lblThongBao.ForeColor = Color.Red;
            }
        }

        private void LoadAuditLogData()
        {
            try
            {
                if (dgvAuditLog == null) return;

                string query = @"
                    SELECT LOG_ID, LOG_TIME, USERNAME, ACTION, 
                           TABLE_NAME, RECORD_ID, IP_ADDRESS 
                    FROM AUDIT_LOG 
                    WHERE TABLE_NAME = 'NHANVIEN' 
                    ORDER BY LOG_TIME DESC";

                OracleDataAdapter adapter = new OracleDataAdapter(query, connection);
                DataTable dt = new DataTable();
                adapter.Fill(dt);

                dgvAuditLog.DataSource = dt;
            }
            catch (Exception ex)
            {
                // Không hiển thị lỗi nếu tab audit không có
                Console.WriteLine($"Audit log error: {ex.Message}");
            }
        }

        private void btnThemNV_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtMaNV.Text) ||
                string.IsNullOrWhiteSpace(txtHoTen.Text) ||
                string.IsNullOrWhiteSpace(txtSDT.Text) ||
                string.IsNullOrWhiteSpace(txtEmail.Text) ||
                string.IsNullOrWhiteSpace(txtMatKhau.Text))
            {
                MessageBox.Show("Vui lòng nhập đầy đủ thông tin bắt buộc (*)", "Cảnh báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                // SỬA: Bỏ schema prefix
                using (OracleCommand cmd = new OracleCommand("ADD_NHANVIEN", connection))
                {
                    cmd.CommandType = CommandType.StoredProcedure;

                    cmd.Parameters.Add("p_admin_manv", OracleDbType.Int32).Value = currentAdminId;
                    cmd.Parameters.Add("p_manv", OracleDbType.Int32).Value = int.Parse(txtMaNV.Text);
                    cmd.Parameters.Add("p_hotennv", OracleDbType.NVarchar2).Value = txtHoTen.Text;
                    cmd.Parameters.Add("p_sdtnv", OracleDbType.Varchar2).Value = txtSDT.Text;
                    cmd.Parameters.Add("p_diachi", OracleDbType.NVarchar2).Value = txtDiaChi.Text ?? "";
                    cmd.Parameters.Add("p_matkhau", OracleDbType.Varchar2).Value = txtMatKhau.Text;
                    cmd.Parameters.Add("p_gioitinh", OracleDbType.NVarchar2).Value = cmbGioiTinh.SelectedItem?.ToString() ?? "Khác";
                    cmd.Parameters.Add("p_email", OracleDbType.Varchar2).Value = txtEmail.Text;
                    cmd.Parameters.Add("p_luong", OracleDbType.Varchar2).Value = txtLuong.Text ?? "10000000";
                    cmd.Parameters.Add("p_cmnd", OracleDbType.Varchar2).Value = txtCMND.Text ?? "";

                    cmd.ExecuteNonQuery();

                    MessageBox.Show("Thêm nhân viên thành công!", "Thành công",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);

                    ClearForm();
                    LoadNhanVienData();
                    LoadAuditLogData();
                }
            }
            catch (OracleException ex)
            {
                if (ex.Number == 20007)
                {
                    MessageBox.Show("Chỉ ADMIN mới được thêm nhân viên!", "Lỗi quyền",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                else if (ex.Number == 1 || ex.Number == 20020)
                {
                    MessageBox.Show("Mã nhân viên đã tồn tại!", "Lỗi dữ liệu",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                else if (ex.Number == 6550)
                {
                    MessageBox.Show(
                        "Procedure ADD_NHANVIEN không tồn tại hoặc không có quyền!\n\n" +
                        $"Lỗi: {ex.Message}\n\n" +
                        "Vui lòng kiểm tra:\n" +
                        "1. Procedure đã được tạo chưa?\n" +
                        "2. User có quyền EXECUTE chưa?",
                        "Lỗi procedure",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                else
                {
                    MessageBox.Show($"Lỗi Oracle #{ex.Number}: {ex.Message}", "Lỗi",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi: {ex.Message}", "Lỗi",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnXemLuong_Click(object sender, EventArgs e)
        {
            if (dgvNhanVien.SelectedRows.Count == 0)
            {
                MessageBox.Show("Vui lòng chọn một nhân viên để xem lương", "Thông báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            int selectedMaNV = Convert.ToInt32(dgvNhanVien.SelectedRows[0].Cells["MaNV"].Value);

            try
            {
                // Query trực tiếp từ view
                string query = @"
                    SELECT 
                        MaNV,
                        HoTenNV,
                        Luong_Encrypted,
                        CMND_Encrypted
                    FROM V_NHANVIEN_FULL
                    WHERE MaNV = :MaNV";

                using (OracleCommand cmd = new OracleCommand(query, connection))
                {
                    cmd.Parameters.Add("MaNV", OracleDbType.Int32).Value = selectedMaNV;

                    using (OracleDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            int manv = reader.GetInt32(0);
                            string hoten = reader.GetString(1);

                            // Lấy encrypted data
                            string luong = "Không có";
                            string cmnd = "Không có";

                            // Giải mã Luong_RSA
                            if (!reader.IsDBNull(2))
                            {
                                byte[] luongEncrypted = (byte[])reader.GetValue(2);

                                if (luongEncrypted != null && luongEncrypted.Length > 0)
                                {
                                    try
                                    {
                                        using (OracleCommand decryptCmd = new OracleCommand(
                                            "SELECT DECRYPT_RSA(:encrypted) FROM DUAL", connection))
                                        {
                                            decryptCmd.Parameters.Add("encrypted", OracleDbType.Raw).Value = luongEncrypted;
                                            object result = decryptCmd.ExecuteScalar();

                                            if (result != null && result != DBNull.Value)
                                                luong = result.ToString();
                                        }
                                    }
                                    catch
                                    {
                                        luong = "Lỗi giải mã";
                                    }
                                }
                            }

                            // Giải mã CMND_RSA
                            if (!reader.IsDBNull(3))
                            {
                                byte[] cmndEncrypted = (byte[])reader.GetValue(3);

                                if (cmndEncrypted != null && cmndEncrypted.Length > 0)
                                {
                                    try
                                    {
                                        using (OracleCommand decryptCmd = new OracleCommand(
                                            "SELECT DECRYPT_RSA(:encrypted) FROM DUAL", connection))
                                        {
                                            decryptCmd.Parameters.Add("encrypted", OracleDbType.Raw).Value = cmndEncrypted;
                                            object result = decryptCmd.ExecuteScalar();

                                            if (result != null && result != DBNull.Value)
                                                cmnd = result.ToString();
                                        }
                                    }
                                    catch
                                    {
                                        cmnd = "Lỗi giải mã";
                                    }
                                }
                            }

                            // Ghi log
                            LogAuditAction("VIEW_SALARY", "NHANVIEN", selectedMaNV);

                            MessageBox.Show(
                                $"THÔNG TIN NHÂN VIÊN #{manv}\n" +
                                $"Họ tên: {hoten}\n\n" +
                                $"═══════════════════════════\n" +
                                $"Lương: {luong} VND\n" +
                                $"CMND: {cmnd}\n" +
                                $"═══════════════════════════\n\n" +
                                $"⚠ Chỉ ADMIN mới xem được thông tin này",
                                "Thông tin bảo mật",
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Information);
                        }
                        else
                        {
                            MessageBox.Show("Không tìm thấy thông tin nhân viên!", "Lỗi",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }
                    }
                }
            }
            catch (OracleException ex)
            {
                if (ex.Number == 942)
                {
                    MessageBox.Show(
                        "View V_NHANVIEN_FULL không tồn tại hoặc không có quyền!\n\n" +
                        "Chỉ ADMIN mới được xem lương và CMND.\n\n" +
                        "Vui lòng chạy script Fix_All_Connection_Errors.sql",
                        "Lỗi quyền",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                else if (ex.Number == 1031)
                {
                    MessageBox.Show("Chỉ ADMIN mới được xem lương và CMND!", "Lỗi quyền",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                else
                {
                    MessageBox.Show($"Lỗi Oracle #{ex.Number}: {ex.Message}", "Lỗi",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi: {ex.Message}\n\n{ex.StackTrace}", "Lỗi",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LogAuditAction(string action, string tableName, int recordId)
        {
            try
            {
                string logQuery = @"
                    INSERT INTO AUDIT_LOG(USERNAME, ACTION, TABLE_NAME, RECORD_ID)
                    VALUES (:username, :action, :tablename, :recordid)";

                using (OracleCommand logCmd = new OracleCommand(logQuery, connection))
                {
                    logCmd.Parameters.Add("username", OracleDbType.Varchar2).Value = "ADMIN_" + currentAdminId;
                    logCmd.Parameters.Add("action", OracleDbType.Varchar2).Value = action;
                    logCmd.Parameters.Add("tablename", OracleDbType.Varchar2).Value = tableName;
                    logCmd.Parameters.Add("recordid", OracleDbType.Int32).Value = recordId;

                    logCmd.ExecuteNonQuery();
                }
            }
            catch
            {
                // Bỏ qua lỗi log
            }
        }

        private void btnCapNhatLuong_Click(object sender, EventArgs e)
        {
            if (dgvNhanVien.SelectedRows.Count == 0)
            {
                MessageBox.Show("Vui lòng chọn một nhân viên", "Thông báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (string.IsNullOrWhiteSpace(txtLuongMoi.Text))
            {
                MessageBox.Show("Vui lòng nhập lương mới", "Cảnh báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int selectedMaNV = Convert.ToInt32(dgvNhanVien.SelectedRows[0].Cells["MaNV"].Value);
            string selectedName = dgvNhanVien.SelectedRows[0].Cells["HoTenNV"].Value.ToString();

            DialogResult confirm = MessageBox.Show(
                $"Cập nhật lương cho:\n{selectedName} (Mã: {selectedMaNV})\n" +
                $"Lương mới: {txtLuongMoi.Text} VND?",
                "Xác nhận",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (confirm != DialogResult.Yes) return;

            try
            {
                using (OracleCommand cmd = new OracleCommand("UPDATE_LUONG_NHANVIEN", connection))
                {
                    cmd.CommandType = CommandType.StoredProcedure;

                    cmd.Parameters.Add("p_admin_manv", OracleDbType.Int32).Value = currentAdminId;
                    cmd.Parameters.Add("p_manv", OracleDbType.Int32).Value = selectedMaNV;
                    cmd.Parameters.Add("p_luong_moi", OracleDbType.Varchar2).Value = txtLuongMoi.Text;

                    cmd.ExecuteNonQuery();

                    MessageBox.Show("Cập nhật lương thành công!", "Thành công",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);

                    LoadAuditLogData();
                    txtLuongMoi.Clear();
                }
            }
            catch (OracleException ex)
            {
                if (ex.Number == 20008)
                {
                    MessageBox.Show("Chỉ ADMIN mới được cập nhật lương!", "Lỗi quyền",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                else
                {
                    MessageBox.Show($"Lỗi: {ex.Message}", "Lỗi",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void btnTimKiem_Click(object sender, EventArgs e)
        {
            string searchText = txtTimKiem.Text.Trim();

            if (string.IsNullOrEmpty(searchText))
            {
                LoadNhanVienData();
                return;
            }

            try
            {
                string query = @"
                    SELECT 
                        MaNV,
                        HoTenNV,
                        DiaChiNV,
                        GioiTinhNV,
                        NgayTao,
                        NguoiTao
                    FROM V_NHANVIEN_BASIC 
                    WHERE UPPER(HoTenNV) LIKE UPPER(:search) 
                       OR CAST(MaNV AS VARCHAR2(10)) LIKE :search
                    ORDER BY MaNV";

                OracleCommand cmd = new OracleCommand(query, connection);
                cmd.Parameters.Add("search", OracleDbType.NVarchar2).Value = $"%{searchText}%";

                OracleDataAdapter adapter = new OracleDataAdapter(cmd);
                DataTable dt = new DataTable();
                adapter.Fill(dt);

                dgvNhanVien.DataSource = dt;
                lblThongBao.Text = $"Tìm thấy {dt.Rows.Count} nhân viên";
                lblThongBao.ForeColor = dt.Rows.Count > 0 ? Color.Green : Color.Orange;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi tìm kiếm: {ex.Message}", "Lỗi",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void dgvNhanVien_SelectionChanged(object sender, EventArgs e)
        {
            if (dgvNhanVien.SelectedRows.Count > 0)
            {
                DataGridViewRow row = dgvNhanVien.SelectedRows[0];
                txtMaNV.Text = row.Cells["MaNV"].Value?.ToString() ?? "";
                txtHoTen.Text = row.Cells["HoTenNV"].Value?.ToString() ?? "";
                txtDiaChi.Text = row.Cells["DiaChiNV"].Value?.ToString() ?? "";

                if (row.Cells["GioiTinhNV"].Value != null)
                {
                    string gioiTinh = row.Cells["GioiTinhNV"].Value.ToString();
                    if (cmbGioiTinh.Items.Contains(gioiTinh))
                        cmbGioiTinh.SelectedItem = gioiTinh;
                }
            }
        }

        private void ClearForm()
        {
            txtMaNV.Clear();
            txtHoTen.Clear();
            txtSDT.Clear();
            txtEmail.Clear();
            txtDiaChi.Clear();
            txtMatKhau.Text = "NV@123456";
            if (txtLuong != null)
                txtLuong.Text = "10000000";
            if (txtCMND != null)
                txtCMND.Clear();
            if (txtLuongMoi != null)
                txtLuongMoi.Clear();
            cmbGioiTinh.SelectedIndex = -1;
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            // Không đóng connection vì nó được quản lý bởi Database class
        }
    }
}