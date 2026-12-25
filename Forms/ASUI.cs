using SanaPass_EBAAMS.Helpers;
using SanaPass_EBAAMS.Interfaces;
using SanaPass_EBAAMS.Models;
using System;
using SanaPass_EBAAMS.Forms;
using System.Windows.Forms;
using System.Drawing;
using System.Linq;

namespace SanaPass_EBAAMS
{
    public partial class ASUI : Form
    {
        private readonly IEquipmentService _equipmentService;
        private readonly IRequestService _requestService;
        private readonly IReportService _reportService;
        private readonly IUserService _userService;
        private readonly IUserRepository _userRepository;
        private readonly User _currentUser;
        private readonly IBorrowService _borrowService;
        private readonly int _employeeID;

        public ASUI()
        {
            InitializeComponent();
        }
        public ASUI(
            IEquipmentService equipmentService,
            IRequestService requestService,
            IReportService reportService,
            IUserService userService,
            IUserRepository userRepository,
            User currentUser,
            IBorrowService borrowService,
            int employeeID) : this()
        {
            _borrowService =
                borrowService
                ?? throw new ArgumentNullException(nameof(borrowService));

            _employeeID = employeeID;

            btnEquipments.Text = "Equipment";
            btnDashboard.Text = "Dashboard";
            Theme.Shell(this, pnlSideBar, panelContainer, pictureBoxUMLOGO, lblSystem,
                new[] { btnDashboard, btnRequests, btnEquipments, btnUsers, btnPaymentHistories, btnTransactionLogs },
                new[] { btnProfile, btnLogOut });
            Theme.Sidebar(pnlSideBar, lblSystem, btnDashboard, btnRequests, btnEquipments, btnUsers,
                btnPaymentHistories, btnTransactionLogs, btnProfile, btnLogOut);
            BackColor = Theme.Cream;

            _equipmentService =
                equipmentService
                ?? throw new ArgumentNullException(nameof(equipmentService));

            _requestService =
                requestService
                ?? throw new ArgumentNullException(nameof(requestService));

            _reportService =
                reportService
                ?? throw new ArgumentNullException(nameof(reportService));

            _userService =
                userService
                ?? throw new ArgumentNullException(nameof(userService));

            _userRepository =
                userRepository
                ?? throw new ArgumentNullException(nameof(userRepository));

            _currentUser =
                currentUser
                ?? throw new ArgumentNullException(nameof(currentUser));
        }

        private void AdminDashboard_Load(object sender, EventArgs e)
        {
            if (_currentUser != null)
            {
                string displayName = !string.IsNullOrEmpty(_currentUser.username) ? _currentUser.username : "Admin";
                btnProfile.Text = $"Profile ({displayName})";
            }
            else
            {
                btnProfile.Text = "Profile (Admin)";
            }
            if (panelContainer != null)
            {
                try
                {
                    ADashboard dashboardControl = new ADashboard(_reportService, true);
                    SwitchUserControl(dashboardControl);
                    HighlightButton(btnDashboard);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error loading initial view: {ex.Message}", "Initialization Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        private void SwitchUserControl(UserControl userControl)
        {
            if (panelContainer == null || userControl == null)
            {
                return;
            }

            panelContainer.Controls.Clear();
            userControl.Dock = DockStyle.Fill;
            Theme.Minimal(userControl);
            panelContainer.Controls.Add(userControl);
            userControl.BringToFront();
        }

        private void HighlightButton(Button activeButton)
        {
            Theme.Highlight(
                new[] { btnDashboard, btnRequests, btnEquipments, btnUsers, btnPaymentHistories, btnTransactionLogs, btnProfile },
                activeButton);
        }

        private void pnlSideBar_Paint(object sender, PaintEventArgs e)
        {

        }

        private void btnDashboard_Click(object sender, EventArgs e)
        {
            HighlightButton(btnDashboard);
            ADashboard dashboardControl = new ADashboard(_reportService, true);
            SwitchUserControl(dashboardControl);
        }

        private void btnRequests_Click(object sender, EventArgs e)
        {
            HighlightButton(btnRequests);
            if (_requestService != null)
            {
                BorrowRequests borrowRequestsControl = new BorrowRequests(_requestService, _borrowService, _employeeID, true);
                SwitchUserControl(borrowRequestsControl);
            }
            else
            {
                MessageBox.Show("Request service is not available.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnEquipments_Click(object sender, EventArgs e)
        {
            HighlightButton(btnEquipments);

            if (_equipmentService == null)
            {
                MessageBox.Show(
                    "Equipment service is not available.",
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);

                return;
            }

            Equipments equipmentsControl = new Equipments(_equipmentService, true);
            SwitchUserControl(equipmentsControl);
        }

        private void btnUsers_Click(object sender, EventArgs e)
        {
            HighlightButton(btnUsers);

            Users usersControl =
                new Users(_userRepository);

            SwitchUserControl(usersControl);
        }

        private void btnPaymentHistories_Click(object sender, EventArgs e)
        {
            HighlightButton(btnPaymentHistories);
            PaymentHistories paymentHistoryControl = new PaymentHistories();
            SwitchUserControl(paymentHistoryControl);
        }

        private void btnTransactionLogs_Click(object sender, EventArgs e)
        {
            HighlightButton(btnTransactionLogs);
            TransactionLogs transactionLogsControl = new TransactionLogs();
            SwitchUserControl(transactionLogsControl);
        }

        private void btnProfile_Click(object sender, EventArgs e)
        {
            HighlightButton(btnProfile);
            using (UserProfile userProfile = new UserProfile(_currentUser, _userService))
            {
                userProfile.StartPosition = FormStartPosition.CenterParent;
                userProfile.ShowDialog(this);
            }
        }

        private void btnLogOut_Click_1(object sender, EventArgs e)
        {
            if (Theme.ConfirmLogout(this)) Close();
        }
    }
}