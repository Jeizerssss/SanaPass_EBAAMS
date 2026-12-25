using SanaPass_EBAAMS.Helpers;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.IO;
using SanaPass_EBAAMS.DataRepo;
using SanaPass_EBAAMS.Models;

namespace SanaPass_EBAAMS.Forms
{
    public partial class PaymentHistories : UserControl
    {
        private readonly PaymentHistoryRepository _repository = new PaymentHistoryRepository(new MySqlConnectionFactory());
        private List<PaymentHistory> _payments = new List<PaymentHistory>();
        private Dictionary<int, string> _payerNames = new Dictionary<int, string>();

        public PaymentHistories()
        {
            InitializeComponent();
            SetupPaymentHistoryGrid();
            btnARefreshPaymentHistories.Click += btnARefreshPaymentHistories_Click;
            btnPaymentDetails.Click += btnPaymentDetails_Click;
            btnPaymentHistoriesExport.Click += btnPaymentHistoriesExport_Click;
            txtBoxPaymentSearch.TextChanged += txtBoxPaymentSearch_TextChanged;
            cmbPaymentFilter.SelectedIndexChanged += txtBoxPaymentSearch_TextChanged;
            cmbPaymentFilter.Items.Add("All Histories");
            cmbPaymentFilter.SelectedIndex = 0;
            Theme.ListPage(this, "PAYMENT HISTORIES",
                new Control[] { txtBoxPaymentSearch, cmbPaymentFilter, btnARefreshPaymentHistories },
                dgvPaymentHistory,
                new Control[] { label1, lblDate },
                new[] { btnPaymentHistoriesExport, btnPaymentDetails });
            Theme.Placeholder(txtBoxPaymentSearch, "Enter search");
            _payerNames = new UserRepository(new MySqlConnectionFactory()).getAll()
                .ToDictionary(user => user.userID, user => $"{user.uFName} {user.uLName}");
            Theme.ShowNames(dgvPaymentHistory, "userID", "Payer", _payerNames);
            dgvPaymentHistory.Columns["userID"].FillWeight = 160;
            LoadPaymentHistories();
        }
        private void SetupPaymentHistoryGrid()
        {
            dgvPaymentHistory.Columns.Clear();
            dgvPaymentHistory.AutoGenerateColumns = false;

            dgvPaymentHistory.Columns.Add(new DataGridViewTextBoxColumn()
            { Name = "paymentHistoriesID", DataPropertyName = "paymentHistoriesID", HeaderText = "ID", Width = 60, ReadOnly = true });

            dgvPaymentHistory.Columns.Add(new DataGridViewTextBoxColumn()
            { Name = "userID", DataPropertyName = "userID", HeaderText = "User ID", Width = 80, ReadOnly = true });

            dgvPaymentHistory.Columns.Add(new DataGridViewTextBoxColumn()
            { Name = "pHType", DataPropertyName = "pHType", HeaderText = "Type", Width = 120, ReadOnly = true });

            dgvPaymentHistory.Columns.Add(new DataGridViewTextBoxColumn()
            { Name = "amountReceived", DataPropertyName = "amountReceived", HeaderText = "Amount Received", Width = 110, FillWeight = 130, ReadOnly = true });

            dgvPaymentHistory.Columns.Add(new DataGridViewTextBoxColumn()
            { Name = "remainingBalance", DataPropertyName = "remainingBalance", HeaderText = "Remaining Balance", Width = 130, FillWeight = 130, ReadOnly = true });

            dgvPaymentHistory.Columns.Add(new DataGridViewTextBoxColumn()
            { Name = "pDate", DataPropertyName = "pDate", HeaderText = "Time", Width = 110, ReadOnly = true,
              DefaultCellStyle = { Format = "h:mm tt" } });

            Theme.DayBands(dgvPaymentHistory, item => (item as DayHeading)?.pHType);

            dgvPaymentHistory.ReadOnly = true;
            dgvPaymentHistory.AllowUserToAddRows = false;
            dgvPaymentHistory.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvPaymentHistory.MultiSelect = false;
        }

        private void LoadPaymentHistories()
        {
            try
            {
                _payments = _repository.getAll().ToList();
                lblDate.Text = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
                ApplyFilters();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Unable to load payment histories: {ex.Message}", "Payment History Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ApplyFilters()
        {
            string search = txtBoxPaymentSearch.Text.Trim();
            if (search == "Enter search") search = string.Empty;
            var matches = _payments.Where(payment =>
                string.IsNullOrEmpty(search) ||
                payment.paymentHistoriesID.ToString().Contains(search) ||
                PayerName(payment.userID).IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0 ||
                (payment.pHType ?? string.Empty).IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0)
                .OrderByDescending(payment => payment.pDate);

            var rows = new List<PaymentHistory>();

            foreach (var day in matches.GroupBy(payment => payment.pDate.Date))
            {
                int count = day.Count();
                rows.Add(new DayHeading
                {
                    pDate = day.Key,
                    pHType = $"{Theme.DayName(day.Key)}   ·   {count} {(count == 1 ? "payment" : "payments")}" +
                        $"   ·   PHP {day.Sum(payment => payment.amountReceived):N2} received"
                });
                rows.AddRange(day);
            }

            dgvPaymentHistory.DataSource = rows;
        }

        // A line in the list that names the day; it is not a payment.
        private class DayHeading : PaymentHistory
        {
        }

        private void btnARefreshPaymentHistories_Click(object sender, EventArgs e)
        {
            LoadPaymentHistories();
        }

        private void txtBoxPaymentSearch_TextChanged(object sender, EventArgs e)
        {
            ApplyFilters();
        }

        private void btnPaymentDetails_Click(object sender, EventArgs e)
        {
            PaymentHistory payment = dgvPaymentHistory.CurrentRow?.DataBoundItem as PaymentHistory;
            if (payment == null || payment is DayHeading)
            {
                MessageBox.Show("Select a payment record first.", "No Selection", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (var window = Details.Create($"Payment #{payment.paymentHistoriesID}", PayerName(payment.userID), null,
                new (string, string)[]
                {
                    ("Amount received", $"PHP {payment.amountReceived:N2}"),
                    ("Balance before", $"PHP {payment.accountBalance:N2}"),
                    ("Still owed", $"PHP {payment.remainingBalance:N2}"),
                    ("Method", payment.pHType),
                    ("Date", payment.pDate.ToString("MMMM d, yyyy  h:mm tt"))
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
                FileName = $"PaymentHistories_{DateTime.Now:yyyyMMdd_HHmmss}.csv"
            })
            {
                if (dialog.ShowDialog() != DialogResult.OK) return;
                try
                {
                    var rows = dgvPaymentHistory.Rows.Cast<DataGridViewRow>()
                        .Where(row => !row.IsNewRow && !(row.DataBoundItem is DayHeading))
                        .Select(row => string.Join(",", row.Cells.Cast<DataGridViewCell>()
                            .Select(cell => QuoteCsv(cell.Value is DateTime time
                                ? time.ToString("yyyy-MM-dd HH:mm")
                                : Convert.ToString(cell.FormattedValue)))));
                    File.WriteAllLines(dialog.FileName,
                        new[] { "Payment ID,Payer,Type,Amount Received,Remaining Balance,Payment Date" }
                            .Concat(rows));
                    MessageBox.Show("Payment histories exported.", "Export Complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Unable to export payment histories: {ex.Message}", "Export Error",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private string PayerName(int userID)
        {
            return _payerNames.TryGetValue(userID, out string name) ? name : $"User {userID}";
        }

        private static string QuoteCsv(string value)
        {
            return "\"" + (value ?? string.Empty).Replace("\"", "\"\"") + "\"";
        }
    }
}
