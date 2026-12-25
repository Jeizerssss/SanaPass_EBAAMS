using SanaPass_EBAAMS.Helpers;
using SanaPass_EBAAMS.Interfaces;
using SanaPass_EBAAMS.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace SanaPass_EBAAMS.Forms
{
    public partial class SSUI : Form
    {
        private readonly IEquipmentService _equipmentService;
        private readonly IRequestService _requestService;
        private readonly IUserService _userService;
        private readonly User _currentUser;
        private readonly Button[] _navigationButtons;
        private readonly IBorrowService _borrowService;
        private readonly IReportService _reportService;
        private readonly int _employeeID;

        public SSUI()
        {
            InitializeComponent();

            _navigationButtons = new[]
            {
                btnDashboard,
                btnRequests,
                btnEquipment,
                btnPaymentHistories,
                btnFines,
                btnMaintenance,
                btnProfile
            };

            btnProfile.Click += btnProfile_Click;
        }
        public SSUI(
            IEquipmentService equipmentService,
            IRequestService requestService,
            IUserService userService,
            User currentUser,
            IBorrowService borrowService,
            IReportService reportService,
            int employeeID) : this()
        {
            _borrowService =
                borrowService
                ?? throw new ArgumentNullException(nameof(borrowService));

            _reportService =
                reportService
                ?? throw new ArgumentNullException(nameof(reportService));

            _employeeID = employeeID;

            btnEquipment.Text = "Equipment";
            Theme.Shell(this, pnlSideBar, panelContainer, pictureBox1, lblSystemName,
                new[] { btnDashboard, btnRequests, btnEquipment, btnPaymentHistories, btnFines, btnMaintenance },
                new[] { btnProfile, btnLogout });
            Theme.Sidebar(pnlSideBar, lblSystemName, btnDashboard, btnRequests, btnEquipment,
                btnPaymentHistories, btnFines, btnMaintenance, btnProfile, btnLogout);
            BackColor = Theme.Cream;

            _equipmentService =
                equipmentService
                ?? throw new ArgumentNullException(nameof(equipmentService));

            _requestService =
                requestService
                ?? throw new ArgumentNullException(nameof(requestService));

            _userService =
                userService
                ?? throw new ArgumentNullException(nameof(userService));

            _currentUser =
                currentUser
                ?? throw new ArgumentNullException(nameof(currentUser));
        }

        private void SSUI_Load(object sender, EventArgs e)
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
                    NavigationButtonHelper.HighlightButton(
                        _navigationButtons,
                        btnDashboard);
                    SwitchUserControl(new ADashboard(_reportService, false));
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

        private void btnEquipment_Click(object sender, EventArgs e)
        {
            NavigationButtonHelper.HighlightButton(
                _navigationButtons,
                btnEquipment);

            SwitchUserControl(new Equipments(_equipmentService, false));
        }

        private void btnRequests_Click(object sender, EventArgs e)
        {
            NavigationButtonHelper.HighlightButton(
                _navigationButtons,
                btnRequests);

            SwitchUserControl(
                new BorrowRequests(_requestService, _borrowService, _employeeID, false));
        }

        private void btnPaymentHistories_Click(object sender, EventArgs e)
        {
            NavigationButtonHelper.HighlightButton(
                _navigationButtons,
                btnPaymentHistories);

            SwitchUserControl(new PaymentHistories());
        }

        private void btnFines_Click(object sender, EventArgs e)
        {
            NavigationButtonHelper.HighlightButton(
                _navigationButtons,
                btnFines);

            SwitchUserControl(new Fines(_employeeID, null));
        }

        private void btnMaintenance_Click(object sender, EventArgs e)
        {
            NavigationButtonHelper.HighlightButton(
                _navigationButtons,
                btnMaintenance);

            SwitchUserControl(new Maintenance());
        }

        private void btnProfile_Click(object sender, EventArgs e)
        {
            using (var userProfile = new UserProfile(_currentUser, _userService))
            {
                userProfile.StartPosition = FormStartPosition.CenterParent;
                userProfile.ShowDialog(this);
            }
        }

        private void btnLogout_Click(object sender, EventArgs e)
        {
            if (Theme.ConfirmLogout(this)) Close();
        }

        private void btnDashboard_Click(object sender, EventArgs e)
        {
            NavigationButtonHelper.HighlightButton(
                _navigationButtons,
                btnDashboard);

            SwitchUserControl(new ADashboard(_reportService, false));
        }
    }
}
