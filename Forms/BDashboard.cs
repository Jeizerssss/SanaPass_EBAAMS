using SanaPass_EBAAMS.Helpers;
using System.Collections.Generic;
using SanaPass_EBAAMS.DataRepo;
using SanaPass_EBAAMS.Interfaces;
using SanaPass_EBAAMS.Models;
using SanaPass_EBAAMS.Services;
using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace SanaPass_EBAAMS.Forms
{
    public partial class BDashboard : UserControl
    {
        private readonly User _currentUser;
        private readonly IRequestService _requestService;
        private readonly IEquipmentService _equipmentService;

        public event EventHandler BrowseCatalogRequested;
        public event EventHandler ViewAllRequestsRequested;

        public BDashboard()
        {
            InitializeComponent();
            ConfigureRecentRequestsGrid();
            BuildLayout();
        }

        private Label _greeting;

        private void BuildLayout()
        {
            AutoScaleMode = AutoScaleMode.None;
            Controls.Clear();
            BackColor = Color.White;

            var header = Theme.Header("Hello!", lblBorrowerAccount, btnViewAllRequests, btnBorrowNewItem);
            Theme.Button(btnBorrowNewItem, false);
            _greeting = (Label)header.GetControlFromPosition(0, 0).Controls[0];
            var cards = Theme.CardRow(170,
                Theme.Card("ACTIVE BORROWS", lblActiveBorrowsCount),
                Theme.Card("PENDING REQUESTS", lblPendingRequestsCount),
                Theme.Card("OUTSTANDING FINES (PHP)", lblBalanceAmount));
            var caption = new Label
            {
                Text = "Recent requests",
                Dock = DockStyle.Top,
                Height = 34,
                Font = Theme.Bold,
                ForeColor = Theme.Maroon,
                Padding = new Padding(12, 8, 0, 0)
            };
            Theme.Grid(dgvMyRecentRequests);

            Controls.Add(dgvMyRecentRequests);
            Controls.Add(caption);
            Controls.Add(cards);
            Controls.Add(header);
            dgvMyRecentRequests.BringToFront();
        }

        public BDashboard(
            User currentUser,
            IRequestService requestService,
            IEquipmentService equipmentService) : this()
        {
            _equipmentService = equipmentService
                ?? throw new ArgumentNullException(nameof(equipmentService));

            _currentUser = currentUser
                ?? throw new ArgumentNullException(nameof(currentUser));

            _requestService = requestService
                ?? throw new ArgumentNullException(nameof(requestService));

            _greeting.Text = $"Hello, {_currentUser.uFName}";
            lblBorrowerAccount.Text =
                $"Borrower ID: {_currentUser.userID}";

            LoadRecentRequests();
        }

        private void ConfigureRecentRequestsGrid()
        {
            dgvMyRecentRequests.Columns.Clear();
            dgvMyRecentRequests.AutoGenerateColumns = false;
            dgvMyRecentRequests.AllowUserToAddRows = false;
            dgvMyRecentRequests.AllowUserToDeleteRows = false;
            dgvMyRecentRequests.ReadOnly = true;
            dgvMyRecentRequests.SelectionMode =
                DataGridViewSelectionMode.FullRowSelect;
            dgvMyRecentRequests.MultiSelect = false;
            dgvMyRecentRequests.Dock = DockStyle.Fill;
            dgvMyRecentRequests.BackgroundColor = Color.White;
            dgvMyRecentRequests.AutoSizeColumnsMode =
                DataGridViewAutoSizeColumnsMode.Fill;

            dgvMyRecentRequests.Columns.Add(
                new DataGridViewTextBoxColumn
                {
                    Name = "eName",
                    DataPropertyName = "eName",
                    HeaderText = "Equipment Name"
                });

            dgvMyRecentRequests.Columns.Add(
                new DataGridViewTextBoxColumn
                {
                    Name = "rDate",
                    DataPropertyName = "rDate",
                    HeaderText = "Borrow Date",
                    DefaultCellStyle =
                    {
                        Format = "yyyy-MM-dd"
                    }
                });

            dgvMyRecentRequests.Columns.Add(
                new DataGridViewTextBoxColumn
                {
                    Name = "rStatus",
                    DataPropertyName = "rStatus",
                    HeaderText = "Status"
                });

            dgvMyRecentRequests.Columns.Add(
                new DataGridViewTextBoxColumn
                {
                    Name = "rDesc",
                    DataPropertyName = "rDesc",
                    HeaderText = "Purpose / Notes"
                });
        }

        private void LoadRecentRequests()
        {
            if (_currentUser == null || _requestService == null)
            {
                return;
            }

            try
            {
                var requests = _requestService
                    .getRequestsByUserId(_currentUser.userID)
                    .ToList();

                var equipmentNames = _equipmentService
                    .getAllEquipment()
                    .ToDictionary(item => item.equipmentID, item => item.eName);

                dgvMyRecentRequests.DataSource = requests
                    .OrderByDescending(request => request.rDate)
                    .Take(10)
                    .Select(request => new
                    {
                        eName = equipmentNames.TryGetValue(request.equipmentID, out string name) ? name : string.Empty,
                        request.rDate,
                        request.rStatus,
                        request.rDesc
                    })
                    .ToList();

                int pendingCount = requests.Count(request =>
                    request.rStatus == "Pending" ||
                    request.rStatus == "Pending Approval" ||
                    request.rStatus == "Pending Release");

                int activeBorrowCount = requests.Count(request =>
                    request.rStatus == "Pending Return" ||
                    request.rStatus == "Issued");

                var requestIDs = new HashSet<int>(requests.Select(request => request.requestID));
                var factory = new MySqlConnectionFactory();
                var fines = new FineRepository(factory);
                var fineService = new FineService(
                    fines,
                    new RequestRepository(factory),
                    new PaymentHistoryRepository(factory),
                    new TransactionLogRepository(factory));
                double outstanding = fines.getAll()
                    .Where(fine => requestIDs.Contains(fine.requestID))
                    .Sum(fine => fineService.getBalance(fine));

                lblBalanceAmount.Text = outstanding.ToString("N2");

                lblPendingRequestsCount.Text =
                    pendingCount.ToString();

                lblActiveBorrowsCount.Text =
                    activeBorrowCount.ToString();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Unable to load recent requests: {ex.Message}",
                    "Request Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void btnBorrowNewItem_Click(
            object sender,
            EventArgs e)
        {
            BrowseCatalogRequested?.Invoke(this, EventArgs.Empty);
        }

        private void btnViewAllRequests_Click(
            object sender,
            EventArgs e)
        {
            ViewAllRequestsRequested?.Invoke(this, EventArgs.Empty);
        }
    }
}
