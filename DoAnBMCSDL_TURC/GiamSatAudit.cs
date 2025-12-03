using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using Oracle.ManagedDataAccess.Client;
using System.IO;
using System.Collections.Generic;
using System.Windows.Forms.DataVisualization.Charting;

namespace DoAnBMCSDL_TURC
{
    public partial class GiamSatAudit : Form
    {
        private int currentAdminId;
        private OracleConnection connection;

        

        public GiamSatAudit(int adminId)
        {
            InitializeComponent();
            currentAdminId = adminId;

            // THÊM DÒNG NÀY ĐỂ XỬ LÝ PLACEHOLDER
            InitializePlaceholderText();

            // Thiết lập ngày mặc định
            dtpFromDate.Value = DateTime.Now.AddDays(-30);
            dtpToDate.Value = DateTime.Now;
            dtpReportFromDate.Value = DateTime.Now.AddDays(-30);
            dtpReportToDate.Value = DateTime.Now;
        }


        private void InitializePlaceholderText()
        {
            // Xử lý txtIPAddress
            txtIPAddress.Text = "192.168.1.1";
            txtIPAddress.ForeColor = Color.Gray;

            txtIPAddress.Enter += (s, e) => {
                if (txtIPAddress.Text == "192.168.1.1")
                {
                    txtIPAddress.Text = "";
                    txtIPAddress.ForeColor = Color.Black;
                }
            };

            txtIPAddress.Leave += (s, e) => {
                if (string.IsNullOrWhiteSpace(txtIPAddress.Text))
                {
                    txtIPAddress.Text = "192.168.1.1";
                    txtIPAddress.ForeColor = Color.Gray;
                }
            };

            // Xử lý txtUsername
            txtUsername.Text = "ADMIN_999, KH_100, etc.";
            txtUsername.ForeColor = Color.Gray;

            txtUsername.Enter += (s, e) => {
                if (txtUsername.Text == "ADMIN_999, KH_100, etc.")
                {
                    txtUsername.Text = "";
                    txtUsername.ForeColor = Color.Black;
                }
            };

            txtUsername.Leave += (s, e) => {
                if (string.IsNullOrWhiteSpace(txtUsername.Text))
                {
                    txtUsername.Text = "ADMIN_999, KH_100, etc.";
                    txtUsername.ForeColor = Color.Gray;
                }
            };
        }


        private void GiamSatAudit_Load(object sender, EventArgs e)  // THÊM METHOD NÀY
        {
            try
            {
                // Sử dụng connection từ Database class
                connection = Database.Con;

                if (connection == null || connection.State != ConnectionState.Open)
                {
                    MessageBox.Show("Không có kết nối database. Vui lòng đăng nhập lại!", "Lỗi",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    this.Close();
                    return;
                }

                LoadDashboardData();
                LoadFilterOptions();
                LoadAuditDetails();
                CheckLogIntegrity();

                // Load report type
                if (cmbReportType.Items.Count > 0)
                    cmbReportType.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi kết nối: {ex.Message}", "Lỗi",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private void LoadDashboardData()
        {
            try
            {
                LoadSummaryStatistics();
                LoadFailedLoginAlerts();
                LoadLoginChart();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi tải dashboard: {ex.Message}", "Lỗi",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LoadSummaryStatistics()
        {
            try
            {
                // Đăng nhập thành công hôm nay
                string querySuccess = @"
                    SELECT COUNT(*) 
                    FROM AUDIT_LOG 
                    WHERE ACTION = 'LOGIN_SUCCESS' 
                    AND TRUNC(LOG_TIME) = TRUNC(SYSDATE)";

                // Đăng nhập thất bại hôm nay
                string queryFailed = @"
                    SELECT COUNT(*) 
                    FROM AUDIT_LOG 
                    WHERE ACTION = 'LOGIN_FAILED' 
                    AND TRUNC(LOG_TIME) = TRUNC(SYSDATE)";

                // Tổng log 30 ngày
                string queryTotal = @"
                    SELECT COUNT(*) 
                    FROM AUDIT_LOG 
                    WHERE LOG_TIME >= SYSDATE - 30";

                using (OracleCommand cmd = new OracleCommand(querySuccess, connection))
                {
                    object result = cmd.ExecuteScalar();
                    lblTodayLogins.Text = result?.ToString() ?? "0";

                    cmd.CommandText = queryFailed;
                    result = cmd.ExecuteScalar();
                    lblFailedLogins.Text = result?.ToString() ?? "0";

                    cmd.CommandText = queryTotal;
                    result = cmd.ExecuteScalar();
                    lblTotalLogs.Text = result?.ToString() ?? "0";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi tải thống kê: {ex.Message}", "Lỗi",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LoadFailedLoginAlerts()
        {
            try
            {
                // Lấy dữ liệu từ view V_FAILED_LOGIN_ALERT đã tạo trong database
                string query = "SELECT * FROM V_FAILED_LOGIN_ALERT";

                OracleDataAdapter adapter = new OracleDataAdapter(query, connection);
                DataTable dt = new DataTable();
                adapter.Fill(dt);

                dgvFailedLoginAlerts.DataSource = dt;

                if (dt.Rows.Count > 0)
                {
                    lblStatus.Text = $"Có {dt.Rows.Count} cảnh báo đăng nhập sai";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi tải cảnh báo: {ex.Message}", "Lỗi",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LoadLoginChart()
        {
            try
            {
                // Lấy dữ liệu 7 ngày gần nhất
                string query = @"
                    SELECT 
                        TRUNC(LOG_TIME) AS Ngay,
                        COUNT(CASE WHEN ACTION = 'LOGIN_SUCCESS' THEN 1 END) AS ThanhCong,
                        COUNT(CASE WHEN ACTION = 'LOGIN_FAILED' THEN 1 END) AS ThatBai
                    FROM AUDIT_LOG
                    WHERE ACTION IN ('LOGIN_SUCCESS', 'LOGIN_FAILED')
                      AND LOG_TIME >= SYSDATE - 7
                    GROUP BY TRUNC(LOG_TIME)
                    ORDER BY Ngay";

                OracleDataAdapter adapter = new OracleDataAdapter(query, connection);
                DataTable dt = new DataTable();
                adapter.Fill(dt);

                // Xóa dữ liệu cũ
                chartLoginStats.Series["Đăng nhập"].Points.Clear();
                chartLoginStats.Series["Thất bại"].Points.Clear();

                // Thêm dữ liệu mới
                foreach (DataRow row in dt.Rows)
                {
                    DateTime ngay = Convert.ToDateTime(row["Ngay"]);
                    int thanhCong = Convert.ToInt32(row["ThanhCong"]);
                    int thatBai = Convert.ToInt32(row["ThatBai"]);

                    chartLoginStats.Series["Đăng nhập"].Points.AddXY(ngay.ToString("dd/MM"), thanhCong);
                    chartLoginStats.Series["Thất bại"].Points.AddXY(ngay.ToString("dd/MM"), thatBai);
                }

                // Đặt màu
                chartLoginStats.Series["Đăng nhập"].Color = Color.FromArgb(46, 204, 113);
                chartLoginStats.Series["Thất bại"].Color = Color.FromArgb(231, 76, 60);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi tải biểu đồ: {ex.Message}", "Lỗi",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LoadFilterOptions()
        {
            try
            {
                // Load danh sách table name
                string queryTables = @"
                    SELECT DISTINCT TABLE_NAME 
                    FROM AUDIT_LOG 
                    WHERE TABLE_NAME IS NOT NULL 
                    ORDER BY TABLE_NAME";

                using (OracleCommand cmd = new OracleCommand(queryTables, connection))
                {
                    OracleDataReader reader = cmd.ExecuteReader();

                    cmbTableName.Items.Clear();
                    cmbTableName.Items.Add("Tất cả");

                    while (reader.Read())
                    {
                        cmbTableName.Items.Add(reader["TABLE_NAME"].ToString());
                    }

                    cmbTableName.SelectedIndex = 0;
                    reader.Close();
                }

                // Load danh sách action type
                string queryActions = @"
                    SELECT DISTINCT ACTION 
                    FROM AUDIT_LOG 
                    WHERE ACTION IS NOT NULL 
                    ORDER BY ACTION";

                using (OracleCommand cmd = new OracleCommand(queryActions, connection))
                {
                    OracleDataReader reader = cmd.ExecuteReader();

                    cmbActionType.Items.Clear();
                    cmbActionType.Items.Add("Tất cả");

                    while (reader.Read())
                    {
                        cmbActionType.Items.Add(reader["ACTION"].ToString());
                    }

                    cmbActionType.SelectedIndex = 0;
                    reader.Close();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi tải tùy chọn lọc: {ex.Message}", "Lỗi",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LoadAuditDetails()
        {
            try
            {
                string query = @"
                    SELECT 
                        LOG_ID,
                        TO_CHAR(LOG_TIME, 'DD/MM/YYYY HH24:MI:SS') AS LOG_TIME,
                        USERNAME,
                        ACTION,
                        TABLE_NAME,
                        RECORD_ID,
                        IP_ADDRESS,
                        LOG_SIGNATURE
                    FROM AUDIT_LOG 
                    ORDER BY LOG_TIME DESC";

                OracleDataAdapter adapter = new OracleDataAdapter(query, connection);
                DataTable dt = new DataTable();
                adapter.Fill(dt);

                dgvAuditDetails.DataSource = dt;
                lblStatus.Text = $"Đã tải {dt.Rows.Count} bản ghi audit log";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi tải chi tiết audit: {ex.Message}", "Lỗi",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnFilter_Click(object sender, EventArgs e)
        {
            try
            {
                string query = @"
            SELECT 
                LOG_ID,
                TO_CHAR(LOG_TIME, 'DD/MM/YYYY HH24:MI:SS') AS LOG_TIME,
                USERNAME,
                ACTION,
                TABLE_NAME,
                RECORD_ID,
                IP_ADDRESS,
                LOG_SIGNATURE
            FROM AUDIT_LOG 
            WHERE 1=1";

                // Lọc theo thời gian
                if (dtpFromDate.Value != DateTime.MinValue)
                {
                    query += " AND LOG_TIME >= :fromDate";
                }

                if (dtpToDate.Value != DateTime.MinValue)
                {
                    query += " AND LOG_TIME <= :toDate";
                }

                // Lọc theo username (BỎ QUA nếu là placeholder)
                if (!string.IsNullOrWhiteSpace(txtUsername.Text) &&
                    txtUsername.Text != "ADMIN_999, KH_100, etc." &&
                    txtUsername.ForeColor != Color.Gray)
                {
                    query += " AND UPPER(USERNAME) LIKE UPPER(:username)";
                }

                // Lọc theo IP (BỎ QUA nếu là placeholder)
                if (!string.IsNullOrWhiteSpace(txtIPAddress.Text) &&
                    txtIPAddress.Text != "192.168.1.1" &&
                    txtIPAddress.ForeColor != Color.Gray)
                {
                    query += " AND IP_ADDRESS LIKE :ip";
                }

                // Lọc theo action type
                if (cmbActionType.SelectedItem != null && cmbActionType.SelectedItem.ToString() != "Tất cả")
                {
                    query += " AND ACTION = :action";
                }

                // Lọc theo table name
                if (cmbTableName.SelectedItem != null && cmbTableName.SelectedItem.ToString() != "Tất cả")
                {
                    query += " AND TABLE_NAME = :table";
                }

                query += " ORDER BY LOG_TIME DESC";

                OracleCommand cmd = new OracleCommand(query, connection);

                // Thêm parameters
                if (dtpFromDate.Value != DateTime.MinValue)
                    cmd.Parameters.Add("fromDate", OracleDbType.Date).Value = dtpFromDate.Value;

                if (dtpToDate.Value != DateTime.MinValue)
                    cmd.Parameters.Add("toDate", OracleDbType.Date).Value = dtpToDate.Value.AddDays(1);

                if (!string.IsNullOrWhiteSpace(txtUsername.Text) &&
                    txtUsername.Text != "ADMIN_999, KH_100, etc." &&
                    txtUsername.ForeColor != Color.Gray)
                    cmd.Parameters.Add("username", OracleDbType.Varchar2).Value = $"%{txtUsername.Text}%";

                if (!string.IsNullOrWhiteSpace(txtIPAddress.Text) &&
                    txtIPAddress.Text != "192.168.1.1" &&
                    txtIPAddress.ForeColor != Color.Gray)
                    cmd.Parameters.Add("ip", OracleDbType.Varchar2).Value = $"%{txtIPAddress.Text}%";

                if (cmbActionType.SelectedItem != null && cmbActionType.SelectedItem.ToString() != "Tất cả")
                    cmd.Parameters.Add("action", OracleDbType.Varchar2).Value = cmbActionType.SelectedItem.ToString();

                if (cmbTableName.SelectedItem != null && cmbTableName.SelectedItem.ToString() != "Tất cả")
                    cmd.Parameters.Add("table", OracleDbType.Varchar2).Value = cmbTableName.SelectedItem.ToString();

                OracleDataAdapter adapter = new OracleDataAdapter(cmd);
                DataTable dt = new DataTable();
                adapter.Fill(dt);

                dgvAuditDetails.DataSource = dt;
                lblStatus.Text = $"Đã lọc được {dt.Rows.Count} bản ghi";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi lọc dữ liệu: {ex.Message}", "Lỗi",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnClearFilter_Click(object sender, EventArgs e)
        {
            // Reset các điều khiển lọc
            dtpFromDate.Value = DateTime.Now.AddDays(-30);
            dtpToDate.Value = DateTime.Now;
            txtUsername.Clear();
            txtIPAddress.Clear();
            cmbActionType.SelectedIndex = 0;
            cmbTableName.SelectedIndex = 0;

            // Load lại toàn bộ dữ liệu
            LoadAuditDetails();
        }

        private void btnVerifySignature_Click(object sender, EventArgs e)
        {
            if (dgvAuditDetails.SelectedRows.Count == 0)
            {
                MessageBox.Show("Vui lòng chọn một bản ghi để kiểm tra HMAC", "Thông báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                int logId = Convert.ToInt32(dgvAuditDetails.SelectedRows[0].Cells["LogID"].Value);

                using (OracleCommand cmd = new OracleCommand("VERIFY_LOG_INTEGRITY", connection))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.Add("p_log_id", OracleDbType.Int32).Value = logId;
                    cmd.Parameters.Add("result", OracleDbType.Varchar2, 50).Direction = ParameterDirection.ReturnValue;

                    cmd.ExecuteNonQuery();
                    string result = cmd.Parameters["result"].Value.ToString();

                    string message = "";
                    Color color = Color.Black;

                    switch (result)
                    {
                        case "VALID":
                            message = "✓ HMAC hợp lệ - Log không bị sửa đổi";
                            color = Color.Green;
                            break;
                        case "TAMPERED":
                            message = "⚠ HMAC không khớp - Log có thể đã bị sửa đổi!";
                            color = Color.Red;
                            break;
                        case "NOT_FOUND":
                            message = "✗ Không tìm thấy bản ghi log";
                            color = Color.Orange;
                            break;
                        default:
                            message = $"Trạng thái: {result}";
                            break;
                    }

                    lblIntegrityStatus.Text = $"Log integrity: {result}";
                    lblIntegrityStatus.ForeColor = color;

                    MessageBox.Show(message, "Kết quả kiểm tra HMAC",
                        MessageBoxButtons.OK, result == "TAMPERED" ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi kiểm tra HMAC: {ex.Message}", "Lỗi",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void CheckLogIntegrity()
        {
            try
            {
                // Kiểm tra một số bản ghi mẫu
                string query = @"
                    SELECT COUNT(*) as Total,
                           SUM(CASE WHEN VERIFY_LOG_INTEGRITY(LOG_ID) = 'VALID' THEN 1 ELSE 0 END) as Valid
                    FROM (SELECT LOG_ID FROM AUDIT_LOG WHERE ROWNUM <= 100)";

                using (OracleCommand cmd = new OracleCommand(query, connection))
                {
                    OracleDataReader reader = cmd.ExecuteReader();

                    if (reader.Read())
                    {
                        int total = Convert.ToInt32(reader["Total"]);
                        int valid = Convert.ToInt32(reader["Valid"]);

                        if (total > 0)
                        {
                            double percentage = (valid * 100.0) / total;
                            lblIntegrityStatus.Text = $"Log integrity: {percentage:F1}% VALID";
                            lblIntegrityStatus.ForeColor = percentage >= 95 ? Color.Green :
                                                          percentage >= 80 ? Color.Orange : Color.Red;
                        }
                    }

                    reader.Close();
                }
            }
            catch (Exception)
            {
                // Bỏ qua lỗi nếu function chưa được tạo
                lblIntegrityStatus.Text = "Log integrity: UNKNOWN";
                lblIntegrityStatus.ForeColor = Color.Gray;
            }
        }

        private void btnGenerateReport_Click(object sender, EventArgs e)
        {
            try
            {
                string reportType = cmbReportType.SelectedItem?.ToString() ?? "Báo cáo toàn bộ audit";
                DateTime fromDate = dtpReportFromDate.Value;
                DateTime toDate = dtpReportToDate.Value.AddDays(1);

                string query = "";

                switch (reportType)
                {
                    case "Báo cáo đăng nhập":
                        query = @"
                            SELECT 
                                LOG_TIME,
                                USERNAME,
                                ACTION,
                                IP_ADDRESS
                            FROM AUDIT_LOG
                            WHERE ACTION IN ('LOGIN_SUCCESS', 'LOGIN_FAILED')
                              AND LOG_TIME BETWEEN :fromDate AND :toDate
                            ORDER BY LOG_TIME DESC";
                        break;

                    case "Báo cáo hành động nhân viên":
                        query = @"
                            SELECT 
                                LOG_TIME,
                                USERNAME,
                                ACTION,
                                TABLE_NAME,
                                RECORD_ID,
                                IP_ADDRESS
                            FROM AUDIT_LOG
                            WHERE USERNAME LIKE 'ADMIN_%' OR USERNAME LIKE 'NV_%'
                              AND LOG_TIME BETWEEN :fromDate AND :toDate
                            ORDER BY LOG_TIME DESC";
                        break;

                    case "Báo cáo hành động khách hàng":
                        query = @"
                            SELECT 
                                LOG_TIME,
                                USERNAME,
                                ACTION,
                                TABLE_NAME,
                                RECORD_ID,
                                IP_ADDRESS
                            FROM AUDIT_LOG
                            WHERE USERNAME LIKE 'KH_%'
                              AND LOG_TIME BETWEEN :fromDate AND :toDate
                            ORDER BY LOG_TIME DESC";
                        break;

                    default: // Báo cáo toàn bộ audit
                        query = @"
                            SELECT 
                                LOG_ID,
                                LOG_TIME,
                                USERNAME,
                                ACTION,
                                TABLE_NAME,
                                RECORD_ID,
                                IP_ADDRESS,
                                LOG_SIGNATURE
                            FROM AUDIT_LOG
                            WHERE LOG_TIME BETWEEN :fromDate AND :toDate
                            ORDER BY LOG_TIME DESC";
                        break;
                }

                OracleCommand cmd = new OracleCommand(query, connection);
                cmd.Parameters.Add("fromDate", OracleDbType.Date).Value = fromDate;
                cmd.Parameters.Add("toDate", OracleDbType.Date).Value = toDate;

                OracleDataAdapter adapter = new OracleDataAdapter(cmd);
                DataTable dt = new DataTable();
                adapter.Fill(dt);

                // Hiển thị dữ liệu trên biểu đồ
                DisplayReportOnChart(dt, reportType);

                // Ghi log export
                LogExportAction(reportType, dt.Rows.Count);

                MessageBox.Show($"Đã tạo báo cáo '{reportType}' với {dt.Rows.Count} bản ghi", "Thành công",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi tạo báo cáo: {ex.Message}", "Lỗi",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void DisplayReportOnChart(DataTable dt, string reportType)
        {
            chartActionStats.Series.Clear();

            if (dt.Rows.Count == 0)
            {
                chartActionStats.Titles.Clear();
                chartActionStats.Titles.Add("Không có dữ liệu");
                return;
            }

            // Phân tích dữ liệu theo action
            Dictionary<string, int> actionCounts = new Dictionary<string, int>();

            foreach (DataRow row in dt.Rows)
            {
                string action = row["ACTION"]?.ToString() ?? "UNKNOWN";

                if (actionCounts.ContainsKey(action))
                    actionCounts[action]++;
                else
                    actionCounts[action] = 1;
            }

            // Tạo series cho biểu đồ
            Series series = new Series(reportType);
            series.ChartType = SeriesChartType.Pie;
            series.IsValueShownAsLabel = true;
            series.LabelFormat = "#,##0";
            series.Label = "#PERCENT{P1} (#VALY)";

            foreach (var kvp in actionCounts)
            {
                DataPoint point = new DataPoint();
                point.SetValueXY(kvp.Key, kvp.Value);
                point.Label = $"{kvp.Key}\n{kvp.Value}";
                series.Points.Add(point);
            }

            chartActionStats.Series.Add(series);
            chartActionStats.Titles.Clear();
            chartActionStats.Titles.Add($"{reportType}\nTổng: {dt.Rows.Count} bản ghi");
        }

        private void btnExportExcel_Click(object sender, EventArgs e)
        {
            try
            {
                // Lấy dữ liệu từ grid hiện tại
                DataTable dt = (DataTable)dgvAuditDetails.DataSource;

                if (dt == null || dt.Rows.Count == 0)
                {
                    MessageBox.Show("Không có dữ liệu để export", "Cảnh báo",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                SaveFileDialog saveFileDialog = new SaveFileDialog();
                saveFileDialog.Filter = "Excel Files|*.xlsx";
                saveFileDialog.Title = "Export Audit Log to Excel";
                saveFileDialog.FileName = $"Audit_Log_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";

                if (saveFileDialog.ShowDialog() == DialogResult.OK)
                {
                    // Tạo file Excel đơn giản
                    ExportToExcelSimple(dt, saveFileDialog.FileName);

                    // Ghi log export
                    LogExportAction("EXPORT_EXCEL", dt.Rows.Count);

                    MessageBox.Show($"Export thành công!\nĐã lưu tại: {saveFileDialog.FileName}",
                        "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi export: {ex.Message}", "Lỗi",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ExportToExcelSimple(DataTable dt, string filePath)
        {
            // Tạo file CSV đơn giản thay vì Excel (không cần EPPlus)
            using (StreamWriter sw = new StreamWriter(filePath, false, System.Text.Encoding.UTF8))
            {
                // Header
                for (int i = 0; i < dt.Columns.Count; i++)
                {
                    sw.Write(dt.Columns[i].ColumnName);
                    if (i < dt.Columns.Count - 1) sw.Write(",");
                }
                sw.WriteLine();

                // Data
                foreach (DataRow row in dt.Rows)
                {
                    for (int i = 0; i < dt.Columns.Count; i++)
                    {
                        string value = row[i]?.ToString() ?? "";
                        // Escape commas and quotes
                        if (value.Contains(",") || value.Contains("\"") || value.Contains("\n"))
                        {
                            value = "\"" + value.Replace("\"", "\"\"") + "\"";
                        }
                        sw.Write(value);
                        if (i < dt.Columns.Count - 1) sw.Write(",");
                    }
                    sw.WriteLine();
                }
            }
        }

        private void LogExportAction(string action, int recordCount)
        {
            try
            {
                using (OracleCommand cmd = new OracleCommand("EXPORT_AUDIT_LOG", connection))
                {
                    cmd.CommandType = CommandType.StoredProcedure;

                    cmd.Parameters.Add("p_admin_manv", OracleDbType.Int32).Value = currentAdminId;
                    cmd.Parameters.Add("p_from_date", OracleDbType.Date).Value = dtpReportFromDate.Value;
                    cmd.Parameters.Add("p_to_date", OracleDbType.Date).Value = dtpReportToDate.Value;
                    cmd.Parameters.Add("p_cursor", OracleDbType.RefCursor).Direction = ParameterDirection.Output;

                    cmd.ExecuteNonQuery();

                    // Cập nhật trạng thái
                    lblStatus.Text = $"Đã export {recordCount} bản ghi - {DateTime.Now:HH:mm:ss}";
                }
            }
            catch (Exception)
            {
                // Không hiển thị lỗi nếu thất bại
            }
        }

        private void dgvFailedLoginAlerts_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (dgvFailedLoginAlerts.Columns[e.ColumnIndex].Name == "dataGridViewTextBoxColumn2" && e.Value != null)
            {
                int soLanSai;
                if (int.TryParse(e.Value.ToString(), out soLanSai))
                {
                    if (soLanSai >= 5)
                    {
                        e.CellStyle.BackColor = Color.FromArgb(255, 230, 230);
                        e.CellStyle.ForeColor = Color.Red;
                        e.CellStyle.Font = new Font(dgvFailedLoginAlerts.Font, FontStyle.Bold);
                    }
                    else if (soLanSai >= 3)
                    {
                        e.CellStyle.BackColor = Color.FromArgb(255, 255, 200);
                        e.CellStyle.ForeColor = Color.Orange;
                    }
                }
            }
        }

        private void dgvAuditDetails_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (dgvAuditDetails.Columns[e.ColumnIndex].Name == "Action" && e.Value != null)
            {
                string action = e.Value.ToString();

                if (action.Contains("FAILED") || action.Contains("ERROR") || action.Contains("TAMPERED"))
                {
                    e.CellStyle.BackColor = Color.FromArgb(255, 230, 230);
                    e.CellStyle.ForeColor = Color.Red;
                }
                else if (action.Contains("SUCCESS") || action.Contains("VALID"))
                {
                    e.CellStyle.BackColor = Color.FromArgb(230, 255, 230);
                    e.CellStyle.ForeColor = Color.Green;
                }
            }

            if (dgvAuditDetails.Columns[e.ColumnIndex].Name == "IPAddress" && e.Value != null)
            {
                string ip = e.Value.ToString();

                // Nếu IP được hash (dài hơn 10 ký tự và chỉ chứa hex)
                if (ip.Length > 10 && System.Text.RegularExpressions.Regex.IsMatch(ip, @"^[0-9a-fA-F]+$"))
                {
                    e.CellStyle.BackColor = Color.FromArgb(240, 240, 240);
                    e.CellStyle.ForeColor = Color.Gray;
                    e.CellStyle.Font = new Font(dgvAuditDetails.Font, FontStyle.Italic);
                    e.Value = $"HASH({ip.Substring(0, 8)}...)";
                }
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            // Không đóng connection vì nó được quản lý bởi Database class
        }
    }
}