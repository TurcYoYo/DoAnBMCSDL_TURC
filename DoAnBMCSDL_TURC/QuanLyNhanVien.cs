using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using Oracle.ManagedDataAccess.Client;
using System.IO;
using OfficeOpenXml;

namespace DoAnBMCSDL_TURC
{
    public partial class QuanLyNhanVien : Form
    {
        private string connectionString;
        private OracleConnection connection;
        private int currentAdminId;
        private string currentUserRole;
        private object DatabaseConnection;

        public QuanLyNhanVien(int adminId, string userRole)
        {
            InitializeComponent();
            currentAdminId = adminId;
            currentUserRole = userRole;
            lblVaiTro.Text = $"Vai trò: {userRole}";
            connectionString = Database.ConnectionString;
            // Thiết lập ngày mặc định cho audit log
            dtpTuNgay.Value = DateTime.Now.AddDays(-30);
            dtpDenNgay.Value = DateTime.Now;

            // Kiểm tra quyền và ẩn/hiện chức năng
            CheckPermissions();
        }

        private void CheckPermissions()
        {
            bool isAdmin = (currentUserRole == "ADMIN");

            // Chỉ ADMIN mới được thêm NV và xem lương
            btnThemNV.Enabled = isAdmin;
            btnXemLuong.Enabled = isAdmin;
            btnCapNhatLuong.Enabled = isAdmin;
            txtLuongMoi.Enabled = isAdmin;

            // Chỉ ADMIN mới được xem đầy đủ audit log
            if (!isAdmin)
            {
                tabControl1.TabPages.Remove(tabPage2);
            }

            // Hiển thị cảnh báo nếu không phải admin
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
                // Sử dụng connection từ Database class (giống như trong GiamSatAudit)
                connection = Database.Con;

                if (connection == null || connection.State != ConnectionState.Open)
                {
                    MessageBox.Show("Không có kết nối database. Vui lòng đăng nhập lại!", "Lỗi",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    this.Close();
                    return;
                }

                LoadNhanVienData();
                LoadAuditLogData();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi kết nối: {ex.Message}", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LoadNhanVienData()
        {
            try
            {
                string query = "SELECT * FROM V_NHANVIEN_BASIC ORDER BY MaNV";
                OracleDataAdapter adapter = new OracleDataAdapter(query, connection);
                DataTable dt = new DataTable();
                adapter.Fill(dt);

                dgvNhanVien.DataSource = dt;
                lblThongBao.Text = $"Đã tải {dt.Rows.Count} nhân viên";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi tải dữ liệu: {ex.Message}", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LoadAuditLogData()
        {
            try
            {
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
                MessageBox.Show($"Lỗi tải audit log: {ex.Message}", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnThemNV_Click(object sender, EventArgs e)
        {
            // Kiểm tra dữ liệu đầu vào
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
                using (OracleCommand cmd = new OracleCommand("ADD_NHANVIEN", connection))
                {
                    cmd.CommandType = CommandType.StoredProcedure;

                    cmd.Parameters.Add("p_admin_manv", OracleDbType.Int32).Value = currentAdminId;
                    cmd.Parameters.Add("p_manv", OracleDbType.Int32).Value = int.Parse(txtMaNV.Text);
                    cmd.Parameters.Add("p_hotennv", OracleDbType.NVarchar2).Value = txtHoTen.Text;
                    cmd.Parameters.Add("p_sdtnv", OracleDbType.Varchar2).Value = txtSDT.Text;
                    cmd.Parameters.Add("p_diachi", OracleDbType.NVarchar2).Value = txtDiaChi.Text;
                    cmd.Parameters.Add("p_matkhau", OracleDbType.Varchar2).Value = txtMatKhau.Text;
                    cmd.Parameters.Add("p_gioitinh", OracleDbType.NVarchar2).Value = cmbGioiTinh.SelectedItem?.ToString() ?? "Khác";
                    cmd.Parameters.Add("p_email", OracleDbType.Varchar2).Value = txtEmail.Text;
                    cmd.Parameters.Add("p_luong", OracleDbType.Varchar2).Value = txtLuong.Text;
                    cmd.Parameters.Add("p_cmnd", OracleDbType.Varchar2).Value = txtCMND.Text;

                    connection.Open();
                    cmd.ExecuteNonQuery();
                    connection.Close();

                    MessageBox.Show("Thêm nhân viên thành công!", "Thành công",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);

                    // Clear form và reload data
                    ClearForm();
                    LoadNhanVienData();
                    LoadAuditLogData();
                }
            }
            catch (OracleException ex)
            {
                connection.Close();
                if (ex.Number == 20007) // Lỗi quyền
                {
                    MessageBox.Show("Chỉ ADMIN mới được thêm nhân viên!", "Lỗi quyền",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                else if (ex.Number == 1) // Violation unique constraint
                {
                    MessageBox.Show("Mã nhân viên đã tồn tại!", "Lỗi dữ liệu",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                else
                {
                    MessageBox.Show($"Lỗi thêm nhân viên: {ex.Message}", "Lỗi",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            catch (Exception ex)
            {
                connection.Close();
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
                using (OracleCommand cmd = new OracleCommand("VIEW_NHANVIEN_SALARY", connection))
                {
                    cmd.CommandType = CommandType.StoredProcedure;

                    cmd.Parameters.Add("p_admin_manv", OracleDbType.Int32).Value = currentAdminId;
                    cmd.Parameters.Add("p_manv", OracleDbType.Int32).Value = selectedMaNV;
                    cmd.Parameters.Add("p_cursor", OracleDbType.RefCursor).Direction = ParameterDirection.Output;

                    connection.Open();
                    OracleDataReader reader = cmd.ExecuteReader();

                    if (reader.Read())
                    {
                        string luongEncrypted = reader["Luong_Encrypted"]?.ToString();
                        string cmndEncrypted = reader["CMND_Encrypted"]?.ToString();

                        // Giải mã lương và CMND
                        using (OracleCommand decryptCmd = new OracleCommand("SELECT DECRYPT_RSA(:encrypted) FROM DUAL", connection))
                        {
                            decryptCmd.Parameters.Add("encrypted", OracleDbType.Raw).Value =
                                Convert.FromBase64String(luongEncrypted);
                            string luong = decryptCmd.ExecuteScalar()?.ToString();

                            decryptCmd.Parameters.Clear();
                            decryptCmd.Parameters.Add("encrypted", OracleDbType.Raw).Value =
                                Convert.FromBase64String(cmndEncrypted);
                            string cmnd = decryptCmd.ExecuteScalar()?.ToString();

                            MessageBox.Show($"Thông tin nhân viên {selectedMaNV}:\n\n" +
                                          $"Lương: {luong} VND\n" +
                                          $"CMND: {cmnd}",
                                          "Thông tin bảo mật - Chỉ ADMIN",
                                          MessageBoxButtons.OK, MessageBoxIcon.Information);
                        }
                    }

                    reader.Close();
                    connection.Close();
                }
            }
            catch (OracleException ex)
            {
                connection.Close();
                if (ex.Number == 20010) // Lỗi quyền
                {
                    MessageBox.Show("Chỉ ADMIN mới được xem lương và CMND!", "Lỗi quyền",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                else
                {
                    MessageBox.Show($"Lỗi: {ex.Message}", "Lỗi",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            catch (Exception ex)
            {
                connection.Close();
                MessageBox.Show($"Lỗi: {ex.Message}", "Lỗi",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnCapNhatLuong_Click(object sender, EventArgs e)
        {
            if (dgvNhanVien.SelectedRows.Count == 0)
            {
                MessageBox.Show("Vui lòng chọn một nhân viên để cập nhật lương", "Thông báo",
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

            DialogResult confirm = MessageBox.Show($"Bạn có chắc chắn muốn cập nhật lương cho nhân viên:\n" +
                                                 $"{selectedName} (Mã: {selectedMaNV})\n" +
                                                 $"Lương mới: {txtLuongMoi.Text} VND?",
                                                 "Xác nhận cập nhật",
                                                 MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            if (confirm != DialogResult.Yes) return;

            try
            {
                using (OracleCommand cmd = new OracleCommand("UPDATE_LUONG_NHANVIEN", connection))
                {
                    cmd.CommandType = CommandType.StoredProcedure;

                    cmd.Parameters.Add("p_admin_manv", OracleDbType.Int32).Value = currentAdminId;
                    cmd.Parameters.Add("p_manv", OracleDbType.Int32).Value = selectedMaNV;
                    cmd.Parameters.Add("p_luong_moi", OracleDbType.Varchar2).Value = txtLuongMoi.Text;

                    connection.Open();
                    cmd.ExecuteNonQuery();
                    connection.Close();

                    MessageBox.Show("Cập nhật lương thành công!", "Thành công",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);

                    // Ghi lại audit log và reload
                    LoadAuditLogData();
                }
            }
            catch (OracleException ex)
            {
                connection.Close();
                if (ex.Number == 20008) // Lỗi quyền
                {
                    MessageBox.Show("Chỉ ADMIN mới được cập nhật lương!", "Lỗi quyền",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                else
                {
                    MessageBox.Show($"Lỗi cập nhật lương: {ex.Message}", "Lỗi",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            catch (Exception ex)
            {
                connection.Close();
                MessageBox.Show($"Lỗi: {ex.Message}", "Lỗi",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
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
                string query = "SELECT * FROM V_NHANVIEN_BASIC WHERE UPPER(HoTenNV) LIKE UPPER(:search) ORDER BY MaNV";
                OracleCommand cmd = new OracleCommand(query, connection);
                cmd.Parameters.Add("search", OracleDbType.NVarchar2).Value = $"%{searchText}%";

                OracleDataAdapter adapter = new OracleDataAdapter(cmd);
                DataTable dt = new DataTable();
                adapter.Fill(dt);

                dgvNhanVien.DataSource = dt;
                lblThongBao.Text = $"Tìm thấy {dt.Rows.Count} nhân viên";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi tìm kiếm: {ex.Message}", "Lỗi",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnXemAudit_Click(object sender, EventArgs e)
        {
            try
            {
                DateTime fromDate = dtpTuNgay.Value;
                DateTime toDate = dtpDenNgay.Value.AddDays(1); // Bao gồm cả ngày cuối
                string actionType = cmbLoaiAudit.SelectedItem?.ToString();

                string query = @"
                    SELECT LOG_ID, LOG_TIME, USERNAME, ACTION, 
                           TABLE_NAME, RECORD_ID, IP_ADDRESS 
                    FROM AUDIT_LOG 
                    WHERE TABLE_NAME = 'NHANVIEN' 
                    AND LOG_TIME BETWEEN :fromDate AND :toDate";

                if (actionType != null && actionType != "Tất cả")
                {
                    query += " AND ACTION = :action";
                }

                query += " ORDER BY LOG_TIME DESC";

                OracleCommand cmd = new OracleCommand(query, connection);
                cmd.Parameters.Add("fromDate", OracleDbType.Date).Value = fromDate;
                cmd.Parameters.Add("toDate", OracleDbType.Date).Value = toDate;

                if (actionType != null && actionType != "Tất cả")
                {
                    cmd.Parameters.Add("action", OracleDbType.Varchar2).Value = actionType;
                }

                OracleDataAdapter adapter = new OracleDataAdapter(cmd);
                DataTable dt = new DataTable();
                adapter.Fill(dt);

                dgvAuditLog.DataSource = dt;
                lblThongBao.Text = $"Đã tải {dt.Rows.Count} bản ghi audit log";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi tải audit log: {ex.Message}", "Lỗi",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnXuatBaoCao_Click(object sender, EventArgs e)
        {
            SaveFileDialog saveFileDialog = new SaveFileDialog();
            saveFileDialog.Filter = "Excel Files|*.xlsx";
            saveFileDialog.Title = "Xuất báo cáo Audit Log";
            saveFileDialog.FileName = $"Audit_Log_NhanVien_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";

            if (saveFileDialog.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    using (ExcelPackage excel = new ExcelPackage())
                    {
                        ExcelWorksheet worksheet = excel.Workbook.Worksheets.Add("Audit Log");

                        // Header
                        worksheet.Cells[1, 1].Value = "LOG_ID";
                        worksheet.Cells[1, 2].Value = "THỜI GIAN";
                        worksheet.Cells[1, 3].Value = "NGƯỜI DÙNG";
                        worksheet.Cells[1, 4].Value = "HÀNH ĐỘNG";
                        worksheet.Cells[1, 5].Value = "BẢNG";
                        worksheet.Cells[1, 6].Value = "ID BẢN GHI";
                        worksheet.Cells[1, 7].Value = "ĐỊA CHỈ IP";

                        // Style header
                        using (var range = worksheet.Cells[1, 1, 1, 7])
                        {
                            range.Style.Font.Bold = true;
                            range.Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
                            range.Style.Fill.BackgroundColor.SetColor(Color.LightBlue);
                            range.Style.Border.Bottom.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
                        }

                        // Data
                        DataTable dt = (DataTable)dgvAuditLog.DataSource;
                        if (dt != null)
                        {
                            for (int i = 0; i < dt.Rows.Count; i++)
                            {
                                worksheet.Cells[i + 2, 1].Value = dt.Rows[i]["LOG_ID"];
                                worksheet.Cells[i + 2, 2].Value = dt.Rows[i]["LOG_TIME"];
                                worksheet.Cells[i + 2, 3].Value = dt.Rows[i]["USERNAME"];
                                worksheet.Cells[i + 2, 4].Value = dt.Rows[i]["ACTION"];
                                worksheet.Cells[i + 2, 5].Value = dt.Rows[i]["TABLE_NAME"];
                                worksheet.Cells[i + 2, 6].Value = dt.Rows[i]["RECORD_ID"];
                                worksheet.Cells[i + 2, 7].Value = dt.Rows[i]["IP_ADDRESS"];
                            }

                            // Auto fit columns
                            worksheet.Cells[worksheet.Dimension.Address].AutoFitColumns();
                        }

                        // Lưu file
                        FileInfo excelFile = new FileInfo(saveFileDialog.FileName);
                        excel.SaveAs(excelFile);

                        MessageBox.Show($"Xuất báo cáo thành công!\nĐã lưu tại: {saveFileDialog.FileName}",
                            "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Lỗi xuất báo cáo: {ex.Message}", "Lỗi",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void dgvNhanVien_SelectionChanged(object sender, EventArgs e)
        {
            if (dgvNhanVien.SelectedRows.Count > 0)
            {
                DataGridViewRow row = dgvNhanVien.SelectedRows[0];
                txtMaNV.Text = row.Cells["MaNV"].Value.ToString();
                txtHoTen.Text = row.Cells["HoTenNV"].Value.ToString();
                txtSDT.Text = row.Cells["SDT"].Value.ToString();
                txtEmail.Text = row.Cells["Email"].Value.ToString();
                txtDiaChi.Text = row.Cells["DiaChi"].Value.ToString();

                string gioiTinh = row.Cells["GioiTinh"].Value.ToString();
                cmbGioiTinh.SelectedItem = gioiTinh;

                // Reset các trường bảo mật
                txtMatKhau.Text = "NV@123456";
                txtLuong.Text = "10000000";
                txtCMND.Text = "";
                txtLuongMoi.Text = "";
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
            txtLuong.Text = "10000000";
            txtCMND.Clear();
            txtLuongMoi.Clear();
            cmbGioiTinh.SelectedIndex = -1;
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            connection?.Close();
        }

        private void label4_Click(object sender, EventArgs e)
        {

        }
    }
}