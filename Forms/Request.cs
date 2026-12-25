using SanaPass_EBAAMS.DataRepo;
using SanaPass_EBAAMS.Helpers;
using SanaPass_EBAAMS.Interfaces;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using SanaPass_EBAAMS.Models;

namespace SanaPass_EBAAMS.Forms
{
    public partial class BorrowRequests : UserControl
    {
        private readonly IRequestService _requestService;
        private readonly IBorrowService _borrowService;
        private readonly int _handledBy;
        private readonly Button _btnRelease = new Button { Text = "Release" };
        private readonly Button _btnReject = new Button { Text = "Reject" };
        private List<SanaPass_EBAAMS.Models.Request> _requests =
            new List<SanaPass_EBAAMS.Models.Request>();

        // 1. Default parameterless constructor required by the Visual Studio Designer
        public BorrowRequests()
        {
            InitializeComponent();
            SetupDataGridViewColumns();
            btnARefreshRequest.Click += btnARefreshRequest_Click;
            btnARequestDetails.Click += btnARequestDetails_Click;
            btnAApproveAll.Click += btnAApproveAll_Click;
            btnAReturnAll.Click += btnAReturnAll_Click;
            cmbAFilterStatus.SelectedIndexChanged += textBox1_TextChanged;
            btnAApproveAll.Text = "Approve";
            btnAReturnAll.Text = "Return";
            _btnRelease.Click += btnRelease_Click;
            _btnReject.Click += btnReject_Click;
            cmbAFilterStatus.Items.AddRange(new object[]
            {
                "All", "Pending", "Pending Approval", "Pending Release",
                "Pending Return", "Returned", "Rejected", "Cancelled"
            });
            cmbAFilterStatus.SelectedIndex = 0;
            Theme.ListPage(this, "REQUESTS",
                new Control[] { txtBoxARequestSearch, cmbAFilterStatus, btnARefreshRequest },
                dgvARequests,
                new Control[] { label1, lblATotalRequest },
                new[] { btnAApproveAll, _btnRelease, btnAReturnAll, _btnReject, btnARequestDetails });
            Theme.Button(btnAApproveAll, false);
            Theme.Placeholder(txtBoxARequestSearch, "Enter search");
            dgvARequests.SelectionChanged += (sender, e) => UpdateActions();
            dgvARequests.DataBindingComplete += (sender, e) => UpdateActions();
        }

        // 2. Dependency Injection constructor used by the admin and staff dashboards
        public BorrowRequests(
            IRequestService requestService,
            IBorrowService borrowService,
            int handledBy,
            bool isAdmin) : this()
        {
            // Administrators approve; releasing and receiving items is staff work.
            _btnRelease.Visible = !isAdmin;
            btnAReturnAll.Visible = !isAdmin;

            _requestService = requestService
                ?? throw new ArgumentNullException(nameof(requestService));
            _borrowService = borrowService
                ?? throw new ArgumentNullException(nameof(borrowService));
            _handledBy = handledBy;
            LoadNames();
            LoadBorrowRequests();
        }

        private readonly Dictionary<int, string> _borrowerNames = new Dictionary<int, string>();
        private readonly Dictionary<int, string> _equipmentNames = new Dictionary<int, string>();

        private void LoadNames()
        {
            var factory = new MySqlConnectionFactory();

            foreach (var user in new UserRepository(factory).getAll())
            {
                _borrowerNames[user.userID] = $"{user.uFName} {user.uLName}";
            }

            foreach (var item in new EquipmentRepository(factory).getAll())
            {
                _equipmentNames[item.equipmentID] = item.eName;
            }

            Theme.ShowNames(dgvARequests, "userID", "Borrower", _borrowerNames);
            Theme.ShowNames(dgvARequests, "equipmentID", "Equipment", _equipmentNames);
            dgvARequests.Columns["rLocation"].Visible = false;
        }

        private static bool NameMatches(Dictionary<int, string> names, int id, string search)
        {
            return names.TryGetValue(id, out string name) &&
                name.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        // Opens the list already narrowed to one status.
        public void ShowStatus(string status)
        {
            cmbAFilterStatus.SelectedItem = status;
        }

        private void BorrowRequests_Load(object sender, EventArgs e)
        {
            if (_requestService != null)
            {
                LoadBorrowRequests();
            }
        }

        private void LoadBorrowRequests()
        {
            try
            {
                _requests = _requestService.getAllRequests().ToList();
                ApplyRequestFilters();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading requests: {ex.Message}", "Data Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BorrowRequests_Load_1(object sender, EventArgs e)
        {

        }

        private void textBox1_TextChanged(object sender, EventArgs e)
        {
            ApplyRequestFilters();
        }

        private void dgvARequests_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            
        }

        private void SetupDataGridViewColumns()
        {
            dgvARequests.Columns.Clear();
            dgvARequests.AutoGenerateColumns = false;
            dgvARequests.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvARequests.MultiSelect = true;
            dgvARequests.AllowUserToAddRows = false;

            // Define columns manually for precise control
            dgvARequests.Columns.Add(new DataGridViewTextBoxColumn()
            {
                Name = "requestID",
                DataPropertyName = "requestID",
                HeaderText = "ID",
                Width = 60,
                ReadOnly = true
            });

            dgvARequests.Columns.Add(new DataGridViewTextBoxColumn()
            {
                Name = "userID",
                DataPropertyName = "userID",
                HeaderText = "Borrower ID",
                Width = 150,
                ReadOnly = true
            });

            dgvARequests.Columns.Add(new DataGridViewTextBoxColumn()
            {
                Name = "equipmentID",
                DataPropertyName = "equipmentID",
                HeaderText = "Equipment ID",
                Width = 180,
                ReadOnly = true
            });

            dgvARequests.Columns.Add(new DataGridViewTextBoxColumn()
            {
                Name = "rLocation",
                DataPropertyName = "rLocation",
                HeaderText = "Location",
                Width = 60,
                ReadOnly = true
            });

            dgvARequests.Columns.Add(new DataGridViewTextBoxColumn()
            {
                Name = "rDate",
                DataPropertyName = "rDate",
                HeaderText = "Borrow Date",
                Width = 120,
                ReadOnly = true
            });

            dgvARequests.Columns.Add(new DataGridViewTextBoxColumn()
            {
                Name = "rStatus",
                DataPropertyName = "rStatus",
                HeaderText = "Status",
                Width = 100,
                ReadOnly = true
            });
        }

        private void ApplyRequestFilters()
        {
            if (dgvARequests == null)
            {
                return;
            }

            string search = txtBoxARequestSearch.Text.Trim();
            if (search == "Enter search")
            {
                search = string.Empty;
            }

            string status = cmbAFilterStatus.SelectedItem == null
                ? string.Empty
                : cmbAFilterStatus.SelectedItem.ToString();

            var filtered = _requests.Where(request =>
                (string.IsNullOrEmpty(search) ||
                 request.requestID.ToString().Contains(search) ||
                 NameMatches(_borrowerNames, request.userID, search) ||
                 NameMatches(_equipmentNames, request.equipmentID, search) ||
                 request.userID.ToString().Contains(search) ||
                 request.equipmentID.ToString().Contains(search) ||
                 (request.rDesc ?? string.Empty).IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0) &&
                (string.IsNullOrEmpty(status) || status == "All" || request.rStatus == status))
                .ToList();

            dgvARequests.DataSource = filtered;
            lblATotalRequest.Text = filtered.Count.ToString();
        }

        private void btnARefreshRequest_Click(object sender, EventArgs e)
        {
            LoadBorrowRequests();
        }

        private void btnARequestDetails_Click(object sender, EventArgs e)
        {
            if (dgvARequests.CurrentRow == null ||
                !(dgvARequests.CurrentRow.DataBoundItem is SanaPass_EBAAMS.Models.Request request))
            {
                MessageBox.Show("Select a request to view its details.", "No Selection",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            _equipmentNames.TryGetValue(request.equipmentID, out string item);
            _borrowerNames.TryGetValue(request.userID, out string borrower);
            string place = int.TryParse(request.rLocation, out int locationID)
                ? new LocationRepository(new MySqlConnectionFactory()).getById(locationID)?.lName
                : request.rLocation;

            using (var window = Details.Create($"Borrow request #{request.requestID}", item, request.rStatus,
                new (string, string)[]
                {
                    ("Borrower", borrower),
                    ("Borrow date", request.rDate.ToString("MMMM d, yyyy")),
                    ("Location", place),
                    ("Purpose", request.rDesc)
                }))
            {
                window.ShowDialog(this);
            }
        }

        private void UpdateActions()
        {
            var statuses = dgvARequests.SelectedRows
                .Cast<DataGridViewRow>()
                .Select(row => (row.DataBoundItem as SanaPass_EBAAMS.Models.Request)?.rStatus)
                .ToList();

            bool awaiting = statuses.Any(status => status == "Pending" || status == "Pending Approval");
            btnAApproveAll.Enabled = awaiting;
            _btnReject.Enabled = awaiting || statuses.Contains("Pending Release");
            _btnRelease.Enabled = statuses.Contains("Pending Release");
            btnAReturnAll.Enabled = statuses.Contains("Pending Return") || statuses.Contains("Issued");
            btnARequestDetails.Enabled = statuses.Count > 0;
        }

        private void btnAApproveAll_Click(object sender, EventArgs e)
        {
            RunOnSelected("approve",
                request => _borrowService.approveRequest(request.requestID, _handledBy));
        }

        private void btnRelease_Click(object sender, EventArgs e)
        {
            RunOnSelected("release",
                request => _borrowService.releaseEquipment(request.requestID, _handledBy));
        }

        private void btnReject_Click(object sender, EventArgs e)
        {
            string reason = null;

            RunOnSelected("reject",
                request => _borrowService.rejectRequest(request.requestID, _handledBy, reason),
                count => AskRejectionReason(count, out reason));
        }

        private bool AskRejectionReason(int count, out string reason)
        {
            using (var dialog = new Form { Text = "Reject Requests" })
            {
                var reasonBox = new TextBox { Multiline = true, MaxLength = 150 };
                var reject = new Button { Text = "Reject", DialogResult = DialogResult.OK };
                var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel };
                Theme.Dialog(dialog, $"REJECT {count} REQUEST(S)",
                    new (string, Control)[] { ("Reason (optional)", reasonBox) },
                    cancel, reject);
                dialog.CancelButton = cancel;

                bool confirmed = dialog.ShowDialog(this) == DialogResult.OK;
                reason = reasonBox.Text;
                return confirmed;
            }
        }

        private void btnAReturnAll_Click(object sender, EventArgs e)
        {
            RunOnSelected("return", request =>
            {
                DialogResult damaged = MessageBox.Show(
                    $"Request #{request.requestID}: was the equipment returned damaged?",
                    "Return Condition",
                    MessageBoxButtons.YesNoCancel,
                    MessageBoxIcon.Question);

                if (damaged == DialogResult.Cancel)
                {
                    _cancelled.Add(request.requestID);
                    return false;
                }

                return _borrowService.processReturn(
                        request.requestID,
                        _handledBy,
                        damaged == DialogResult.Yes ? "Damaged" : "Good",
                        DateTime.Now);
            });
        }

        private void RunOnSelected(
            string action,
            Func<SanaPass_EBAAMS.Models.Request, bool> run,
            Func<int, bool> confirm = null)
        {
            if (_borrowService == null)
            {
                return;
            }

            var selected = dgvARequests.SelectedRows
                .Cast<DataGridViewRow>()
                .Select(row => row.DataBoundItem as SanaPass_EBAAMS.Models.Request)
                .Where(request => request != null)
                .ToList();

            if (selected.Count == 0)
            {
                MessageBox.Show($"Select at least one request to {action}.", "No Selection",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            bool confirmed = confirm != null
                ? confirm(selected.Count)
                : MessageBox.Show($"Do you want to {action} {selected.Count} selected request(s)?", "Confirm",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;

            if (!confirmed)
            {
                return;
            }

            _cancelled.Clear();
            var failed = selected.Where(request => !run(request)).ToList();
            LoadBorrowRequests();
            ReportResult(action, selected.Count - failed.Count,
                failed.Where(request => !_cancelled.Contains(request.requestID)).ToList());
        }

        // Returns the user backed out of; they are not failures.
        private readonly HashSet<int> _cancelled = new HashSet<int>();

        // Says what happened, and for anything skipped, why.
        private void ReportResult(string action, int done, List<SanaPass_EBAAMS.Models.Request> skipped)
        {
            if (done == 0 && skipped.Count == 0)
            {
                return;
            }

            string past = action == "approve" ? "approved"
                : action == "reject" ? "rejected"
                : action == "release" ? "released"
                : "returned";
            var lines = new List<string>();

            if (done > 0)
            {
                lines.Add(done == 1 ? $"Request {past}." : $"{done} requests {past}.");
            }

            if (skipped.Count > 0)
            {
                if (done > 0) lines.Add("");
                lines.Add($"Not {past}:");
                var items = new EquipmentRepository(new MySqlConnectionFactory()).getAll()
                    .ToDictionary(item => item.equipmentID);

                foreach (var request in skipped)
                {
                    items.TryGetValue(request.equipmentID, out Equipment item);
                    _borrowerNames.TryGetValue(request.userID, out string borrower);
                    lines.Add($"• {item?.eName} ({borrower}): {SkipReason(action, request.requestID, item)}");
                }
            }

            MessageBox.Show(string.Join(Environment.NewLine, lines), "Requests", MessageBoxButtons.OK,
                skipped.Count > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
        }

        private string SkipReason(string action, int requestID, Equipment item)
        {
            string status = _requests.FirstOrDefault(r => r.requestID == requestID)?.rStatus;
            bool awaiting = status == "Pending" || status == "Pending Approval";
            bool rightStatus =
                action == "approve" ? awaiting :
                action == "reject" ? awaiting || status == "Pending Release" :
                action == "release" ? status == "Pending Release" :
                status == "Pending Return" || status == "Issued";

            if (!rightStatus)
            {
                return action == "release" && awaiting
                    ? "it has not been approved yet."
                    : $"its status is {status}.";
            }

            if ((action == "approve" || action == "release") && item?.eStatus != "Available")
            {
                return $"the item is {item?.eStatus}.";
            }

            return action == "approve"
                ? "the item is already held by another request."
                : "the change could not be saved.";
        }

        private void lblARequest_Click(object sender, EventArgs e)
        {

        }

        private void lblATotalRequest_Click(object sender, EventArgs e)
        {

        }
    }
}
