using Oracle.ManagedDataAccess.Client;
using System;
using System.Data;
using System.Windows.Forms;

namespace DoAnBMCSDL_TURC
{
    public partial class QuanLyDonHang_THanhToan : Form
    {
        private string connectionString;
        private int currentUserId;
        private string userRole;
        private DataTable dtOrders;
        private DataTable dtOrderDetails;


        public QuanLyDonHang_THanhToan(int userId, string role)
        {
            InitializeComponent();
            this.currentUserId = userId;
            this.userRole = role;

            // SỬA: Sử dụng Database.Con thay vì tạo connection mới
            if (Database.Con == null || Database.Con.State != ConnectionState.Open)
            {
                MessageBox.Show("Không có kết nối database. Vui lòng đăng nhập lại!", "Lỗi",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                this.Close();
                return;
            }

            SetupPermissions();
            AttachEvents();
            LoadOrders();
        }

        private void SetupPermissions()
        {
            btnUpdateStatus.Enabled = (userRole == "ADMIN" || userRole == "STAFF");
            btnViewPayment.Enabled = (userRole == "ADMIN");
            btnCalculateRevenue.Enabled = (userRole == "ADMIN");
            btnCreateOrder.Enabled = (userRole == "ADMIN" || userRole == "STAFF");
        }

        private void AttachEvents()
        {
            dgvOrders.SelectionChanged += DgvOrders_SelectionChanged;
            btnSearch.Click += BtnSearch_Click;
            btnRefresh.Click += (s, e) => LoadOrders();
            btnCreateOrder.Click += BtnCreateOrder_Click;
            btnUpdateStatus.Click += BtnUpdateStatus_Click;
            btnViewPayment.Click += BtnViewPayment_Click;
            btnExportOrder.Click += BtnExportOrder_Click;
            btnCalculateRevenue.Click += BtnCalculateRevenue_Click;
        }

        private void LoadOrders()
        {
            try
            {
                using (OracleConnection conn = new OracleConnection(connectionString))
                {
                    conn.Open();
                    string query = "";

                    if (userRole == "ADMIN" || userRole == "STAFF")
                    {
                        query = @"SELECT 
                            d.MaDon,
                            d.MaKH,
                            k.HoTenKH,
                            d.NgayDat,
                            d.TongTien,
                            d.PhiShip,
                            d.ThueVAT,
                            ht.TenHTTT AS HinhThucThanhToan
                        FROM DonDatHang d
                        JOIN KhachHang k ON d.MaKH = k.MaKH
                        LEFT JOIN HinhThucThanhToan ht ON d.MaHTTT = ht.MaHTTT
                        ORDER BY d.NgayDat DESC";
                    }
                    else
                    {
                        query = @"SELECT 
                            d.MaDon,
                            d.MaKH,
                            d.NgayDat,
                            d.TongTien,
                            d.PhiShip,
                            d.ThueVAT
                        FROM DonDatHang d
                        WHERE d.MaKH = :MaKH
                        ORDER BY d.NgayDat DESC";
                    }

                    using (OracleDataAdapter adapter = new OracleDataAdapter(query, conn))
                    {
                        if (userRole != "ADMIN" && userRole != "STAFF")
                        {
                            adapter.SelectCommand.Parameters.Add("MaKH", OracleDbType.Int32).Value = currentUserId;
                        }

                        dtOrders = new DataTable();
                        adapter.Fill(dtOrders);
                    }

                    dgvOrders.DataSource = dtOrders;

                    if (dgvOrders.Columns.Contains("TongTien"))
                    {
                        dgvOrders.Columns["TongTien"].DefaultCellStyle.Format = "N0";
                        dgvOrders.Columns["TongTien"].HeaderText = "Tổng tiền";
                    }
                    if (dgvOrders.Columns.Contains("PhiShip"))
                    {
                        dgvOrders.Columns["PhiShip"].DefaultCellStyle.Format = "N0";
                        dgvOrders.Columns["PhiShip"].HeaderText = "Phí ship";
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi tải đơn hàng: {ex.Message}", "Lỗi",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LoadOrderDetails(int orderId)
        {
            try
            {
                using (OracleConnection conn = new OracleConnection(connectionString))
                {
                    conn.Open();
                    string query = @"SELECT 
                        ct.MaSach,
                        s.TenSach,
                        ct.SoLuongCTDDH AS SoLuong,
                        ct.DonGiaCTDDH AS DonGia,
                        (ct.SoLuongCTDDH * ct.DonGiaCTDDH) AS ThanhTien
                    FROM ChiTietDonDH ct
                    JOIN Sach s ON ct.MaSach = s.MaSach
                    WHERE ct.MaDon = :MaDon";

                    using (OracleDataAdapter adapter = new OracleDataAdapter(query, conn))
                    {
                        adapter.SelectCommand.Parameters.Add("MaDon", OracleDbType.Int32).Value = orderId;
                        dtOrderDetails = new DataTable();
                        adapter.Fill(dtOrderDetails);
                    }

                    dgvOrderDetails.DataSource = dtOrderDetails;

                    if (dgvOrderDetails.Columns.Contains("DonGia"))
                        dgvOrderDetails.Columns["DonGia"].DefaultCellStyle.Format = "N0";
                    if (dgvOrderDetails.Columns.Contains("ThanhTien"))
                        dgvOrderDetails.Columns["ThanhTien"].DefaultCellStyle.Format = "N0";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi tải chi tiết: {ex.Message}", "Lỗi",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void DgvOrders_SelectionChanged(object sender, EventArgs e)
        {
            if (dgvOrders.SelectedRows.Count > 0)
            {
                int orderId = Convert.ToInt32(dgvOrders.SelectedRows[0].Cells["MaDon"].Value);
                LoadOrderDetails(orderId);
            }
        }

        private void BtnSearch_Click(object sender, EventArgs e)
        {
            if (!string.IsNullOrEmpty(txtSearch.Text))
            {
                DataView dv = dtOrders.DefaultView;
                dv.RowFilter = $"MaDon = {txtSearch.Text} OR HoTenKH LIKE '%{txtSearch.Text}%'";
            }
        }

        private void BtnCreateOrder_Click(object sender, EventArgs e)
        {
            // Hiển thị form nhập liệu đơn giản ngay trên cùng form
            using (var dialog = new Form())
            {
                dialog.Text = "Tạo đơn hàng mới";
                dialog.Size = new System.Drawing.Size(400, 300);
                dialog.StartPosition = FormStartPosition.CenterParent;

                var txtMaKH = new TextBox { Location = new System.Drawing.Point(120, 30), Width = 200 };
                var txtTongTien = new TextBox { Location = new System.Drawing.Point(120, 70), Width = 200 };
                var btnOK = new Button { Text = "Tạo", Location = new System.Drawing.Point(120, 150), Width = 100 };
                var btnCancel = new Button { Text = "Hủy", Location = new System.Drawing.Point(230, 150), Width = 100 };

                dialog.Controls.Add(new Label { Text = "Mã KH:", Location = new System.Drawing.Point(30, 33) });
                dialog.Controls.Add(txtMaKH);
                dialog.Controls.Add(new Label { Text = "Tổng tiền:", Location = new System.Drawing.Point(30, 73) });
                dialog.Controls.Add(txtTongTien);
                dialog.Controls.Add(btnOK);
                dialog.Controls.Add(btnCancel);

                btnOK.Click += (s, ev) => dialog.DialogResult = DialogResult.OK;
                btnCancel.Click += (s, ev) => dialog.DialogResult = DialogResult.Cancel;

                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        using (OracleConnection conn = new OracleConnection(connectionString))
                        {
                            conn.Open();

                            // Lấy mã đơn mới
                            OracleCommand cmdMax = new OracleCommand(
                                "SELECT NVL(MAX(MaDon), 0) + 1 FROM DonDatHang", conn);
                            int newOrderId = Convert.ToInt32(cmdMax.ExecuteScalar());

                            // Gọi procedure
                            OracleCommand cmd = new OracleCommand("CREATE_DONDATHANG", conn);
                            cmd.CommandType = CommandType.StoredProcedure;

                            cmd.Parameters.Add("p_madon", OracleDbType.Int32).Value = newOrderId;
                            cmd.Parameters.Add("p_makh", OracleDbType.Int32).Value = int.Parse(txtMaKH.Text);
                            cmd.Parameters.Add("p_tongtien", OracleDbType.Decimal).Value = decimal.Parse(txtTongTien.Text);
                            cmd.Parameters.Add("p_phiship", OracleDbType.Decimal).Value = 15000;
                            cmd.Parameters.Add("p_thuevat", OracleDbType.Decimal).Value = 10;
                            cmd.Parameters.Add("p_mahttt", OracleDbType.Int32).Value = 1;
                            cmd.Parameters.Add("p_madcgh", OracleDbType.Int32).Value = DBNull.Value;
                            cmd.Parameters.Add("p_sothetindung", OracleDbType.Varchar2).Value = "1234-5678-9012-3456";
                            cmd.Parameters.Add("p_ghichuthanhtoan", OracleDbType.Varchar2).Value = "Thanh toán online";

                            cmd.ExecuteNonQuery();

                            MessageBox.Show($"Tạo đơn hàng #{newOrderId} thành công!", "Thành công",
                                MessageBoxButtons.OK, MessageBoxIcon.Information);
                            LoadOrders();
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Lỗi: {ex.Message}", "Lỗi",
                            MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void BtnUpdateStatus_Click(object sender, EventArgs e)
        {
            if (dgvOrders.SelectedRows.Count == 0)
            {
                MessageBox.Show("Vui lòng chọn đơn hàng!", "Thông báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int orderId = Convert.ToInt32(dgvOrders.SelectedRows[0].Cells["MaDon"].Value);

            // Form cập nhật trạng thái đơn giản
            using (var dialog = new Form())
            {
                dialog.Text = $"Cập nhật trạng thái đơn #{orderId}";
                dialog.Size = new System.Drawing.Size(400, 200);
                dialog.StartPosition = FormStartPosition.CenterParent;

                var cboStatus = new ComboBox
                {
                    Location = new System.Drawing.Point(120, 30),
                    Width = 200,
                    DropDownStyle = ComboBoxStyle.DropDownList
                };

                // Load trạng thái
                try
                {
                    using (OracleConnection conn = new OracleConnection(connectionString))
                    {
                        conn.Open();
                        string query = "SELECT MaTT, TenTT FROM TrangThai ORDER BY MaTT";
                        OracleDataAdapter da = new OracleDataAdapter(query, conn);
                        DataTable dt = new DataTable();
                        da.Fill(dt);
                        cboStatus.DataSource = dt;
                        cboStatus.DisplayMember = "TenTT";
                        cboStatus.ValueMember = "MaTT";
                    }
                }
                catch { }

                var btnOK = new Button { Text = "Cập nhật", Location = new System.Drawing.Point(120, 100), Width = 100 };
                var btnCancel = new Button { Text = "Hủy", Location = new System.Drawing.Point(230, 100), Width = 100 };

                dialog.Controls.Add(new Label { Text = "Trạng thái:", Location = new System.Drawing.Point(30, 33) });
                dialog.Controls.Add(cboStatus);
                dialog.Controls.Add(btnOK);
                dialog.Controls.Add(btnCancel);

                btnOK.Click += (s, ev) => dialog.DialogResult = DialogResult.OK;
                btnCancel.Click += (s, ev) => dialog.DialogResult = DialogResult.Cancel;

                if (dialog.ShowDialog() == DialogResult.OK && cboStatus.SelectedIndex >= 0)
                {
                    try
                    {
                        using (OracleConnection conn = new OracleConnection(connectionString))
                        {
                            conn.Open();
                            OracleCommand cmd = new OracleCommand("UPDATE_TRANGTHAI_DONHANG", conn);
                            cmd.CommandType = CommandType.StoredProcedure;

                            cmd.Parameters.Add("p_manv", OracleDbType.Int32).Value = currentUserId;
                            cmd.Parameters.Add("p_madon", OracleDbType.Int32).Value = orderId;
                            cmd.Parameters.Add("p_matt", OracleDbType.Int32).Value = cboStatus.SelectedValue;
                            cmd.Parameters.Add("p_ghichu", OracleDbType.NVarchar2).Value = "Cập nhật từ hệ thống";

                            cmd.ExecuteNonQuery();

                            MessageBox.Show("Cập nhật trạng thái thành công!", "Thành công",
                                MessageBoxButtons.OK, MessageBoxIcon.Information);
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Lỗi: {ex.Message}", "Lỗi",
                            MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void BtnViewPayment_Click(object sender, EventArgs e)
        {
            if (dgvOrders.SelectedRows.Count == 0)
            {
                MessageBox.Show("Vui lòng chọn đơn hàng!", "Thông báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int orderId = Convert.ToInt32(dgvOrders.SelectedRows[0].Cells["MaDon"].Value);

            try
            {
                using (OracleConnection conn = new OracleConnection(connectionString))
                {
                    conn.Open();
                    OracleCommand cmd = new OracleCommand(
                        "SELECT GET_SOTHE_DECRYPTED(:MaDon) FROM DUAL", conn);
                    cmd.Parameters.Add("MaDon", OracleDbType.Int32).Value = orderId;

                    string cardNumber = cmd.ExecuteScalar()?.ToString();

                    MessageBox.Show($"Số thẻ: {cardNumber ?? "Không có"}\n\n" +
                        "⚠ Chỉ Admin mới xem được thông tin này!",
                        "Thông tin thanh toán",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi: {ex.Message}", "Lỗi",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnExportOrder_Click(object sender, EventArgs e)
        {
            if (dgvOrders.SelectedRows.Count == 0)
            {
                MessageBox.Show("Vui lòng chọn đơn hàng!", "Thông báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int orderId = Convert.ToInt32(dgvOrders.SelectedRows[0].Cells["MaDon"].Value);
            MessageBox.Show($"Xuất hóa đơn #{orderId}\nChức năng đang phát triển!", "Thông báo",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void BtnCalculateRevenue_Click(object sender, EventArgs e)
        {
            try
            {
                using (OracleConnection conn = new OracleConnection(connectionString))
                {
                    conn.Open();
                    OracleCommand cmd = new OracleCommand(
                        "SELECT CALC_TOTAL_REVENUE(NULL, NULL) FROM DUAL", conn);

                    decimal revenue = Convert.ToDecimal(cmd.ExecuteScalar());

                    MessageBox.Show($"TỔNG DOANH THU TOÀN HỆ THỐNG\n\n" +
                        $"{revenue:N0} VNĐ\n\n" +
                        "⚠ Chỉ Admin mới xem được thông tin này!",
                        "BÁO CÁO DOANH THU",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi: {ex.Message}", "Lỗi",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }


    }
}