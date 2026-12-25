using System.Drawing;
using SanaPass_EBAAMS.Helpers;
using SanaPass_EBAAMS.DataRepo;
using SanaPass_EBAAMS.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace SanaPass_EBAAMS.Forms
{
    public partial class TransactionLogs : UserControl
    {
        private readonly TransactionLogRepository _repository =
            new TransactionLogRepository(
                new MySqlConnectionFactory());

        private List<TransactionLog> _logs =
            new List<TransactionLog>();

        private readonly Dictionary<int, string> _employeeAccounts = new Dictionary<int, string>();
        private readonly Dictionary<int, string> _requestAccounts = new Dictionary<int, string>();

        public TransactionLogs()
        {
            InitializeComponent();
            SetupGrid();

            btnARefreshTransactionLogs.Click +=
                btnARefreshTransactionLogs_Click;

            btnPaymentDetails.Click +=
                btnPaymentDetails_Click;

            btnPaymentHistoriesExport.Click +=
                btnPaymentHistoriesExport_Click;

            txtBoxLogSearch.TextChanged +=
                txtBoxLogSearch_TextChanged;

            cmbLogsFilter.SelectedIndexChanged +=
                txtBoxLogSearch_TextChanged;

            cmbLogsFilter.Items.Add("All Histories");
            cmbLogsFilter.SelectedIndex = 0;

            Theme.ListPage(this, "TRANSACTION LOGS",
                new Control[] { txtBoxLogSearch, cmbLogsFilter, btnARefreshTransactionLogs },
                dgvTransactionLogs,
                new Control[] { label1, lblDate },
                new[] { btnPaymentHistoriesExport, btnPaymentDetails });
            Theme.Placeholder(txtBoxLogSearch, "Enter search");
            LoadLogs();
        }

        private void SetupGrid()
        {
            dgvTransactionLogs.AutoGenerateColumns = false;
            dgvTransactionLogs.Columns.Clear();
            dgvTransactionLogs.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "transactionLogID", DataPropertyName = "transactionLogID",
                HeaderText = "Log ID", Width = 90, ReadOnly = true
            });
            dgvTransactionLogs.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "tlDate", DataPropertyName = "tlDate",
                HeaderText = "Time", Width = 160, ReadOnly = true,
                DefaultCellStyle = { Format = "h:mm tt" }
            });
            dgvTransactionLogs.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "requestID", DataPropertyName = "requestID",
                HeaderText = "Request ID", Width = 110, ReadOnly = true
            });
            dgvTransactionLogs.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "equipmentID", DataPropertyName = "equipmentID",
                HeaderText = "Equipment ID", Width = 110, ReadOnly = true
            });
            dgvTransactionLogs.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "handledBy", DataPropertyName = "handledBy",
                HeaderText = "Handled By", Width = 200, FillWeight = 170, ReadOnly = true
            });
            dgvTransactionLogs.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "tlType", DataPropertyName = "tlType",
                HeaderText = "Transaction", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                ReadOnly = true
            });
            // An ID of zero means the entry has none, so leave the cell empty.
            dgvTransactionLogs.CellFormatting += (sender, e) =>
            {
                if (e.RowIndex >= 0 && dgvTransactionLogs.Rows[e.RowIndex].DataBoundItem is DayHeading)
                {
                    e.Value = string.Empty;
                    e.FormattingApplied = true;
                }
                else if (e.RowIndex >= 0 && dgvTransactionLogs.Columns[e.ColumnIndex].Name == "handledBy" &&
                    dgvTransactionLogs.Rows[e.RowIndex].DataBoundItem is TransactionLog row)
                {
                    e.Value = Account(row);
                    e.FormattingApplied = true;
                }
                else if (e.Value is int id && id == 0)
                {
                    e.Value = string.Empty;
                    e.FormattingApplied = true;
                }
            };

            Theme.DayBands(dgvTransactionLogs, item => (item as DayHeading)?.tlType);

            // Numbers need little room; the transaction name needs the most.
            foreach (var (column, weight) in new[]
            {
                ("transactionLogID", 55), ("tlDate", 75), ("requestID", 75),
                ("equipmentID", 100), ("handledBy", 175), ("tlType", 220)
            })
            {
                dgvTransactionLogs.Columns[column].FillWeight = weight;
            }

            dgvTransactionLogs.ReadOnly = true;
            dgvTransactionLogs.AllowUserToAddRows = false;
            dgvTransactionLogs.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvTransactionLogs.MultiSelect = false;
        }

        private void LoadLogs()
        {
            try
            {
                LoadAccounts();
                _logs = _repository.getAll().ToList();
                lblDate.Text = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
                ApplyFilters();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Unable to load transaction logs: {ex.Message}", "Transaction Log Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LoadAccounts()
        {
            var factory = new MySqlConnectionFactory();
            var accounts = new UserRepository(factory).getAll()
                .ToDictionary(user => user.userID, user => $"{user.uFName} {user.uLName} ({user.username})");

            _employeeAccounts.Clear();
            foreach (var employee in new EmployeeRepository(factory).getAll())
            {
                if (accounts.TryGetValue(employee.userID, out string account))
                {
                    _employeeAccounts[employee.employeeID] = account;
                }
            }

            _requestAccounts.Clear();
            foreach (var request in new RequestRepository(factory).getAll())
            {
                if (accounts.TryGetValue(request.userID, out string account))
                {
                    _requestAccounts[request.requestID] = account;
                }
            }
        }

        // Entries with no employee were made by the borrower who owns the request.
        private string Account(TransactionLog log)
        {
            var source = log.handledBy > 0 ? _employeeAccounts : _requestAccounts;
            int key = log.handledBy > 0 ? log.handledBy : log.requestID;

            return source.TryGetValue(key, out string account) ? account : string.Empty;
        }

        private void ApplyFilters()
        {
            string search = txtBoxLogSearch.Text.Trim();
            if (search == "Enter search") search = string.Empty;
            var matches = _logs.Where(log =>
                string.IsNullOrEmpty(search) ||
                log.transactionLogID.ToString().Contains(search) ||
                log.requestID.ToString().Contains(search) ||
                Account(log).IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0 ||
                (log.tlType ?? string.Empty).IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0)
                .OrderByDescending(log => log.tlDate);

            var rows = new List<TransactionLog>();

            foreach (var day in matches.GroupBy(log => log.tlDate.Date))
            {
                int count = day.Count();
                rows.Add(new DayHeading
                {
                    tlDate = day.Key,
                    tlType = $"{Theme.DayName(day.Key)}   ·   {count} {(count == 1 ? "entry" : "entries")}"
                });
                rows.AddRange(day);
            }

            dgvTransactionLogs.DataSource = rows;
        }

        // A line in the list that names the day; it is not a log entry.
        private class DayHeading : TransactionLog
        {
        }

        private void btnARefreshTransactionLogs_Click(object sender, EventArgs e)
        {
            LoadLogs();
        }

        private void txtBoxLogSearch_TextChanged(object sender, EventArgs e)
        {
            ApplyFilters();
        }

        private void btnPaymentDetails_Click(object sender, EventArgs e)
        {
            TransactionLog log = dgvTransactionLogs.CurrentRow?.DataBoundItem as TransactionLog;
            if (log == null || log is DayHeading)
            {
                MessageBox.Show("Select a transaction log first.", "No Selection", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            // Borrowing entries record the request, so the item comes from there.
            int equipmentID = log.equipmentID > 0 || log.requestID <= 0
                ? log.equipmentID
                : new RequestRepository(new MySqlConnectionFactory()).getById(log.requestID)?.equipmentID ?? 0;
            string item = equipmentID > 0
                ? new EquipmentRepository(new MySqlConnectionFactory()).getById(equipmentID)?.eName
                : null;
            // "EQUIPMENT_ISSUED" reads better as "Equipment issued".
            string what = (log.tlType ?? "").Replace('_', ' ').ToLower();
            if (what.Length > 0) what = char.ToUpper(what[0]) + what.Substring(1);

            using (var window = Details.Create($"Log #{log.transactionLogID}", what, null,
                new (string, string)[]
                {
                    ("Handled by", Account(log)),
                    ("Request", log.requestID > 0 ? $"#{log.requestID}" : "None"),
                    ("Equipment", item ?? "None"),
                    ("Date", log.tlDate.ToString("MMMM d, yyyy  h:mm tt"))
                }))
            {
                window.ShowDialog(this);
            }
        }

        private void btnPaymentHistoriesExport_Click(object sender, EventArgs e)
        {
            using (var dialog = new SaveFileDialog
            {
                Filter = "CSV files (*.csv)|*.csv|Text files (*.txt)|*.txt",
                FileName = $"TransactionLogs_{DateTime.Now:yyyyMMdd_HHmmss}.csv"
            })
            {
                if (dialog.ShowDialog() != DialogResult.OK) return;
                try
                {
                    var lines = dgvTransactionLogs.Rows.Cast<DataGridViewRow>()
                        .Where(row => !row.IsNewRow && !(row.DataBoundItem is DayHeading))
                        .Select(row => string.Join(",", row.Cells.Cast<DataGridViewCell>()
                            .Select(cell => "\"" + ((cell.Value is DateTime time
                                ? time.ToString("yyyy-MM-dd HH:mm")
                                : Convert.ToString(cell.FormattedValue) ?? string.Empty)).Replace("\"", "\"\"") + "\"")));
                    File.WriteAllLines(dialog.FileName,
                        new[] { "Log ID,Date,Request ID,Equipment ID,Handled By,Transaction" }.Concat(lines));
                    MessageBox.Show("Transaction logs exported.", "Export Complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Unable to export transaction logs: {ex.Message}", "Export Error",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
    }
}
