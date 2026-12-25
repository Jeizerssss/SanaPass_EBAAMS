using SanaPass_EBAAMS.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using SanaPass_EBAAMS.DataRepo;
using SanaPass_EBAAMS.Interfaces;
using SanaPass_EBAAMS.Models;
using SanaPass_EBAAMS.Services;

namespace SanaPass_EBAAMS.Forms
{
    public partial class Fines : UserControl
    {
        private readonly IFineRepository _fineRepository;
        private readonly IRequestRepository _requestRepository;
        private readonly IFineService _fineService;
        private readonly int _handledBy;
        private readonly int? _borrowerID;
        private List<Fine> _fines = new List<Fine>();
        private Dictionary<int, double> _balances = new Dictionary<int, double>();
        private Dictionary<int, string> _borrowers = new Dictionary<int, string>();

        public Fines()
            : this(0, null)
        {
        }

        public Fines(int handledBy, int? borrowerID)
        {
            InitializeComponent();

            _handledBy = handledBy;
            _borrowerID = borrowerID;

            IDbConnectionFactory connectionFactory =
                new MySqlConnectionFactory();

            _requestRepository =
                new RequestRepository(connectionFactory);

            _fineRepository =
                new FineRepository(connectionFactory);

            IPaymentHistoryRepository paymentHistoryRepository =
                new PaymentHistoryRepository(connectionFactory);

            ITransactionLogRepository transactionLogRepository =
                new TransactionLogRepository(connectionFactory);

            _fineService =
                new FineService(
                    _fineRepository,
                    _requestRepository,
                    paymentHistoryRepository,
                    transactionLogRepository);

            SetupFinesGrid();

            btnARefreshFines.Click +=
                btnARefreshFines_Click;

            btnARequestDetails.Click +=
                btnARequestDetails_Click;

            btnSettleFine.Click +=
                btnSettleFine_Click;

            txtBoxAFinesSearch.TextChanged +=
                txtBoxAFinesSearch_TextChanged;

            cmbAFilterStatus.SelectedIndexChanged +=
                txtBoxAFinesSearch_TextChanged;

            cmbAFilterStatus.Items.AddRange(
                new object[]
                {
                    "All",
                    "Unpaid",
                    "Partial",
                    "Paid"
                });

            cmbAFilterStatus.SelectedIndex = 0;
            btnSettleFine.Visible = handledBy > 0;

            Theme.ListPage(this, "FINES",
                new Control[] { txtBoxAFinesSearch, cmbAFilterStatus, btnARefreshFines },
                dgvAFines,
                new Control[] { label1, lblALastChecked },
                new[] { btnSettleFine, btnARequestDetails });
            Theme.Button(btnSettleFine, false);
            Theme.Placeholder(txtBoxAFinesSearch, "Enter search");
            LoadFinesData();
        }

        private void Fines_Load(object sender, EventArgs e)
        {
        }

        private void SetupFinesGrid()
        {
            dgvAFines.Columns.Clear();
            dgvAFines.AutoGenerateColumns = false;

            dgvAFines.Columns.Add(new DataGridViewTextBoxColumn()
            { Name = "fineID", DataPropertyName = "fineID", HeaderText = "Fine ID", Width = 60, ReadOnly = true });

            dgvAFines.Columns.Add(new DataGridViewTextBoxColumn()
            { Name = "requestID", DataPropertyName = "requestID", HeaderText = "Request ID", Width = 100, ReadOnly = true });

            // A borrower looking at their own fines does not need their name on every row.
            dgvAFines.Columns.Add(new DataGridViewTextBoxColumn()
            { Name = "borrower", HeaderText = "Borrower", Width = 160, ReadOnly = true, Visible = !_borrowerID.HasValue });

            dgvAFines.CellFormatting += (sender, e) =>
            {
                if (e.RowIndex >= 0 && dgvAFines.Columns[e.ColumnIndex].Name == "borrower" &&
                    dgvAFines.Rows[e.RowIndex].DataBoundItem is Fine row)
                {
                    e.Value = BorrowerName(row);
                    e.FormattingApplied = true;
                }
            };

            dgvAFines.Columns.Add(new DataGridViewTextBoxColumn()
            { Name = "amount", DataPropertyName = "amount", HeaderText = "Amount", Width = 110, ReadOnly = true, DefaultCellStyle = { Format = "C2" } });

            dgvAFines.Columns.Add(new DataGridViewTextBoxColumn()
            { Name = "balance", HeaderText = "Balance", Width = 110, ReadOnly = true });

            dgvAFines.CellFormatting += (sender, e) =>
            {
                if (e.RowIndex >= 0 && dgvAFines.Columns[e.ColumnIndex].Name == "balance" &&
                    dgvAFines.Rows[e.RowIndex].DataBoundItem is Fine row &&
                    _balances.TryGetValue(row.fineID, out double balance))
                {
                    e.Value = balance.ToString("C2");
                    e.FormattingApplied = true;
                }
            };

            dgvAFines.Columns.Add(new DataGridViewTextBoxColumn()
            { Name = "fDate", DataPropertyName = "fDate", HeaderText = "Date Issued", Width = 130, ReadOnly = true });

            dgvAFines.Columns.Add(new DataGridViewTextBoxColumn()
            { Name = "fineStatus", DataPropertyName = "fineStatus", HeaderText = "Status", Width = 100, ReadOnly = true });

            dgvAFines.ReadOnly = true;
            dgvAFines.AllowUserToAddRows = false;
            dgvAFines.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvAFines.MultiSelect = false;
        }

        private void btnSettleFine_Click(object sender, EventArgs e)
        {
            if (dgvAFines.SelectedRows.Count == 0)
            {
                MessageBox.Show("Please select a fine record to settle.", "No Selection", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            Fine selectedFine = dgvAFines.SelectedRows[0].DataBoundItem as Fine;
            if (selectedFine == null)
            {
                MessageBox.Show("The selected fine is invalid.", "Fine Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            try
            {
                double balance = _fineService.getBalance(selectedFine);

                if (balance <= 0)
                {
                    MessageBox.Show("This fine is already paid.", "Fine Payment",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                if (!AskPaymentAmount(selectedFine, balance, out double amount))
                {
                    return;
                }

                if (!_fineService.processFinePayment(selectedFine.requestID, amount, "Cash", _handledBy))
                {
                    MessageBox.Show("The payment could not be recorded.", "Payment Error",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                LoadFinesData();
                MessageBox.Show("Fine payment recorded.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Unable to record the payment: {ex.Message}", "Payment Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private bool AskPaymentAmount(Fine fine, double balance, out double amount)
        {
            using (var dialog = new Form { Text = "Record Payment" })
            {
                var amountBox = new TextBox { Text = balance.ToString("0.00") };
                var record = new Button { Text = "Record", DialogResult = DialogResult.OK };
                var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel };
                Theme.Dialog(dialog, $"PAY FINE #{fine.fineID}",
                    new (string, Control)[]
                    {
                        ("Balance", new Label { Text = balance.ToString("C2") }),
                        ("Cash received", amountBox)
                    },
                    cancel, record);
                dialog.AcceptButton = record;
                dialog.CancelButton = cancel;

                while (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    if (double.TryParse(amountBox.Text, out amount) && amount > 0 && amount <= balance)
                    {
                        return true;
                    }

                    MessageBox.Show($"Enter an amount above zero and no more than {balance:C2}.",
                        "Invalid Amount", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }

                amount = 0;
                return false;
            }
        }

        private void LoadFinesData()
        {
            try
            {
                _fines = _fineRepository.getAll().ToList();
                if (_borrowerID.HasValue)
                {
                    var requestIDs = new HashSet<int>(
                        _requestRepository
                        .getByUserId(_borrowerID.Value)
                        .Select(request => request.requestID));
                    _fines = _fines.Where(fine => requestIDs.Contains(fine.requestID)).ToList();
                }

                var names = new UserRepository(new MySqlConnectionFactory()).getAll()
                    .ToDictionary(user => user.userID, user => $"{user.uFName} {user.uLName}");
                _borrowers = _requestRepository.getAll()
                    .ToDictionary(request => request.requestID,
                        request => names.TryGetValue(request.userID, out string name) ? name : string.Empty);
                _balances = _fines.ToDictionary(fine => fine.fineID, fine => _fineService.getBalance(fine));
                lblALastChecked.Text = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
                ApplyFilters();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Unable to load fines: {ex.Message}", "Fine List Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private string BorrowerName(Fine fine)
        {
            return _borrowers.TryGetValue(fine.requestID, out string name) ? name : string.Empty;
        }

        private void ApplyFilters()
        {
            if (dgvAFines == null) return;
            string search = txtBoxAFinesSearch.Text.Trim();
            if (search == "Enter search") search = string.Empty;
            string status = cmbAFilterStatus.SelectedItem as string;

            dgvAFines.DataSource = _fines.Where(fine =>
                (string.IsNullOrEmpty(search) || fine.fineID.ToString().Contains(search) ||
                 fine.requestID.ToString().Contains(search) ||
                 BorrowerName(fine).IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0 || fine.amount.ToString().Contains(search)) &&
                (string.IsNullOrEmpty(status) || status == "All" || fine.fineStatus == status))
                .ToList();
        }

        private void btnARefreshFines_Click(object sender, EventArgs e)
        {
            LoadFinesData();
        }

        private void txtBoxAFinesSearch_TextChanged(object sender, EventArgs e)
        {
            ApplyFilters();
        }

        private void btnARequestDetails_Click(object sender, EventArgs e)
        {
            Fine fine = dgvAFines.CurrentRow?.DataBoundItem as Fine;
            if (fine == null)
            {
                MessageBox.Show("Select a fine record first.", "No Selection", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (var window = Details.Create($"Fine #{fine.fineID}", BorrowerName(fine), fine.fineStatus,
                new (string, string)[]
                {
                    ("Request", $"#{fine.requestID}"),
                    ("Amount", $"PHP {fine.amount:N2}"),
                    ("Balance", $"PHP {_fineService.getBalance(fine):N2}"),
                    ("Issued", fine.fDate.ToString("MMMM d, yyyy  h:mm tt"))
                }))
            {
                window.ShowDialog(this);
            }
        }
    }
}