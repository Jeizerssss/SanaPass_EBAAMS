using SanaPass_EBAAMS.Interfaces;
using SanaPass_EBAAMS.Models;
using SanaPass_EBAAMS.Helpers;
using SanaPass_EBAAMS.Forms;
using SanaPass_EBAAMS.Forms.Borrower;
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

            BuildShell();
        }

        // A slim bar across the top, so the page below has the whole width.
        private void BuildShell()
        {
            SuspendLayout();
            AutoScaleMode = AutoScaleMode.None;
            BackgroundImage = null;
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = true;
            MinimizeBox = true;
            ForeColor = Color.Black;
            BackColor = Theme.Cream;
            ClientSize = new Size(1120, 700);
            MinimumSize = new Size(980, 640);
            StartPosition = FormStartPosition.CenterScreen;
            Text = "SanaPass";

            pnlSideBar.Dock = DockStyle.Top;
            pnlSideBar.Height = 68;
            pnlSideBar.BackColor = Theme.Maroon;
            panelContainer.Dock = DockStyle.Fill;
            panelContainer.Padding = Padding.Empty;
            panelContainer.BackColor = Theme.Cream;
            panelContainer.BringToFront();

            pBoxLogo.SetBounds(20, 14, 40, 40);
            pBoxLogo.SizeMode = PictureBoxSizeMode.Zoom;
            lblSystemName.AutoSize = true;
            lblSystemName.ForeColor = Color.White;
            lblSystemName.Location = new Point(66, 19);

            btnDashboard.Text = "Home";
            btnBrowseCatalog.Text = "Browse";
            btnMyRequests.Text = "My requests";
            btnFinesAndPenalties.Text = "Fines";
            btnProfile.Text = _currentUser.uFName;
            btnLogout.Text = "Log out";

            int left = 210;
            foreach (var (button, width) in new[]
            {
                (btnDashboard, 90), (btnBrowseCatalog, 100), (btnMyRequests, 130), (btnFinesAndPenalties, 90)
            })
            {
                Place(button, left, width, AnchorStyles.Left);
                left += width + 6;
            }

            Place(btnLogout, pnlSideBar.Width - 110, 90, AnchorStyles.Right);
            Place(btnProfile, pnlSideBar.Width - 250, 134, AnchorStyles.Right);

            string initials = string.Concat(new[] { _currentUser.uFName, _currentUser.uLName }
                .Where(part => !string.IsNullOrWhiteSpace(part))
                .Select(part => part.Trim().Substring(0, 1).ToUpper()));
            Modern.TopMenu(initials, btnProfile,
                btnDashboard, btnBrowseCatalog, btnMyRequests, btnFinesAndPenalties, btnLogout);
            ResumeLayout(true);
        }

        private static void Place(Button button, int left, int width, AnchorStyles side)
        {
            button.Dock = DockStyle.None;
            button.SetBounds(left, 14, width, 40);
            button.Anchor = AnchorStyles.Top | side;
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 0;
            button.BackColor = Theme.Maroon;
            button.Cursor = Cursors.Hand;
        }

        private void ShowDashboard()
        {
            if (_currentUser == null)
            {
                return;
            }

            var home = new HomePage(_currentUser, _requestService, _equipmentService);
            // Deferred so the page is not removed while it is still handling the click.
            home.BrowseRequested += () => BeginInvoke((Action)(() => btnBrowseCatalog_Click(this, EventArgs.Empty)));
            home.RequestsRequested += () => BeginInvoke((Action)(() => btnMyRequests_Click(this, EventArgs.Empty)));
            home.FinesRequested += () => BeginInvoke((Action)(() => btnFinesAndPenalties_Click(this, EventArgs.Empty)));
            HighlightButton(btnDashboard);
            SwitchUserControl(home);
        }

        private void SwitchUserControl(UserControl userControl)
        {
            var old = panelContainer.Controls.Cast<Control>().ToList();
            userControl.Dock = DockStyle.Fill;
            panelContainer.Controls.Add(userControl);
            userControl.BringToFront();
            old.ForEach(control => control.Dispose());
        }

        private void HighlightButton(Button activeButton)
        {
            Theme.Highlight(_navigationButtons, activeButton);
        }

        private void btnDashboard_Click(object sender, EventArgs e)
        {
            ShowDashboard();
        }

        private void btnBrowseCatalog_Click(object sender, EventArgs e)
        {
            HighlightButton(btnBrowseCatalog);
            SwitchUserControl(new CatalogPage(_currentUser, _equipmentService, _requestService));
        }

        private void btnMyRequests_Click(object sender, EventArgs e)
        {
            HighlightButton(btnMyRequests);
            SwitchUserControl(new RequestsPage(_currentUser, _requestService, _equipmentService));
        }

        private void btnFinesAndPenalties_Click(object sender, EventArgs e)
        {
            HighlightButton(btnFinesAndPenalties);
            SwitchUserControl(new FinesPage(_currentUser, _requestService, _equipmentService));
        }

        private void btnProfile_Click(object sender, EventArgs e)
        {
            using (var profile = new UserProfile(_currentUser, _userService))
            {
                profile.StartPosition = FormStartPosition.CenterParent;
                profile.ShowDialog(this);
            }
        }

        private void btnLogout_Click(object sender, EventArgs e)
        {
            if (Theme.ConfirmLogout(this)) Close();
        }
    }
}
