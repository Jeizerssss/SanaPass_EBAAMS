using SanaPass_EBAAMS.Interfaces;
using SanaPass_EBAAMS.Models;
using SanaPass_EBAAMS.Helpers;
using SanaPass_EBAAMS.Forms;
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
    public partial class BSUI : Form
    {
        private readonly User _currentUser;
        private readonly IEquipmentService _equipmentService;
        private readonly IRequestService _requestService;
        private readonly IUserService _userService;
        private readonly Button[] _navigationButtons;
        public BSUI()
        {
            InitializeComponent();

            _navigationButtons = new[]
            {
                btnDashboard,
                btnBrowseCatalog,
                btnMyRequests,
                btnFinesAndPenalties,
                btnProfile
            };

            Load += (sender, e) => ShowDashboard();
        }

        public BSUI(
            User user,
            IEquipmentService equipmentService,
            IRequestService requestService,
            IUserService userService)
            : this()
        {
            _currentUser =
                user
                ?? throw new ArgumentNullException(nameof(user));

            _equipmentService =
                equipmentService
                ?? throw new ArgumentNullException(nameof(equipmentService));

            _requestService =
                requestService
                ?? throw new ArgumentNullException(nameof(requestService));

            _userService =
                userService
                ?? throw new ArgumentNullException(nameof(userService));

            Theme.Shell(this, pnlSideBar, panelContainer, pBoxLogo, lblSystemName,
                new[] { btnDashboard, btnBrowseCatalog, btnMyRequests, btnFinesAndPenalties },
                new[] { btnProfile, btnLogout });
            panelContainer.Padding = new Padding(24, 12, 24, 12);
            ApplyMinimalStyle();
        }

        private void ShowDashboard()
        {
            if (_currentUser == null)
            {
                return;
            }

            var dashboard = new BDashboard(_currentUser, _requestService, _equipmentService);
            dashboard.BrowseCatalogRequested += btnBrowseCatalog_Click;
            dashboard.ViewAllRequestsRequested += btnMyRequests_Click;
            HighlightButton(btnDashboard);
            SwitchUserControl(dashboard);
        }

        private void SwitchUserControl(UserControl userControl)
        {
            panelContainer.Controls.Clear();
            userControl.Dock = DockStyle.Fill;
            Theme.Minimal(userControl);
            panelContainer.Controls.Add(userControl);
            userControl.BringToFront();
        }

        private void HighlightButton(Button activeButton)
        {
            Theme.Highlight(_navigationButtons, activeButton);
        }

        private void ApplyMinimalStyle()
        {
            BackgroundImage = null;
            BackColor = Theme.Cream;
            panelContainer.BackColor = Theme.Cream;
            Theme.Sidebar(pnlSideBar, lblSystemName, btnDashboard, btnBrowseCatalog,
                btnMyRequests, btnFinesAndPenalties, btnProfile, btnLogout);
        }

        private void btnDashboard_Click(object sender, EventArgs e)
        {
            ShowDashboard();
        }

        private void btnBrowseCatalog_Click(object sender, EventArgs e)
        {
            HighlightButton(btnBrowseCatalog);
            SwitchUserControl(new BrowseCatalog(_equipmentService, _requestService, _currentUser));
        }

        private void btnMyRequests_Click(object sender, EventArgs e)
        {
            HighlightButton(btnMyRequests);
            SwitchUserControl(new MyRequests(_requestService, _currentUser.userID));
        }

        private void btnFinesAndPenalties_Click(object sender, EventArgs e)
        {
            HighlightButton(btnFinesAndPenalties);
            SwitchUserControl(new Fines(0, _currentUser.userID));
        }

        private void btnProfile_Click(object sender, EventArgs e)
        {
            HighlightButton(btnProfile);

            UserProfile profileControl =
                new UserProfile(
                    _currentUser,
                    _userService);

            profileControl.Show();
        }

        private void btnLogout_Click(object sender, EventArgs e)
        {
            if (Theme.ConfirmLogout(this)) Close();
        }
    }
}
