using SanaPass_EBAAMS.DataRepo;
using SanaPass_EBAAMS.Services;
using SanaPass_EBAAMS.Forms;
using SanaPass_EBAAMS.Interfaces;
using SanaPass_EBAAMS.Models;
using System;
using System.Windows.Forms;

namespace SanaPass_EBAAMS
{
    public partial class LogIn : Form
    {
        private readonly IAuthService _authService;
        private readonly IEquipmentService _equipmentService;
        private readonly IRequestService _requestService;
        private readonly IEmployeeRepository _employeeRepository;
        private readonly IReportService _reportService;
        private readonly IUserService _userService;
        private readonly IUserRepository _userRepository;
        private readonly IBorrowService _borrowService;

        // Default constructor for WinForms designer support
        public LogIn()
        {
            InitializeComponent();
            lblSubtitle.AutoSize = true;
            lblSubtitle.Top = lblTitle.Bottom + 2;
            lblSubtitle.Left = lblTitle.Left + (lblTitle.Width - lblSubtitle.PreferredWidth) / 2;
            AcceptButton = btnLogin;
        }

        // Dependency injection constructor
        public LogIn(
            IAuthService authService,
            IEquipmentService equipmentService,
            IRequestService requestService,
            IEmployeeRepository employeeRepository,
            IReportService reportService,
            IUserService userService,
            IUserRepository userRepository,
            IBorrowService borrowService)
            : this()
        {
            _authService =
                authService
                ?? throw new ArgumentNullException(nameof(authService));

            _equipmentService =
                equipmentService
                ?? throw new ArgumentNullException(nameof(equipmentService));

            _requestService =
                requestService
                ?? throw new ArgumentNullException(nameof(requestService));

            _employeeRepository =
                employeeRepository
                ?? throw new ArgumentNullException(nameof(employeeRepository));

            _reportService =
                reportService
                ?? throw new ArgumentNullException(nameof(reportService));

            _userService =
                userService
                ?? throw new ArgumentNullException(nameof(userService));

            _userRepository =
                userRepository
                ?? throw new ArgumentNullException(nameof(userRepository));

            _borrowService =
                borrowService
                ?? throw new ArgumentNullException(nameof(borrowService));
        }

        private void LogIn_Load(object sender, EventArgs e)
        {

        }

        private void txtUsername_TextChanged(object sender, EventArgs e)
        {

        }

        private void btnLogin_Click(object sender, EventArgs e)
        {
            string username = txtUsername.Text.Trim();
            string password = txtPassword.Text;

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            {
                MessageBox.Show(
                    "Please enter both username and password.",
                    "Validation Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                );
                return;
            }

            // Authenticate against database via AuthService
            User loggedInUser = _authService != null ? _authService.login(username, password) : null;

            if (loggedInUser == null)
            {
                MessageBox.Show(
                    "Invalid username or password.",
                    "Login Failed",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
                return;
            }

            if (!string.Equals(loggedInUser.uStatus, "Active", StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show(
                    "Your account is not active. Please wait for an administrator to approve your account.",
                    "Account Not Active",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                return;
            }

            MessageBox.Show(
                $"Login successful! Welcome, {loggedInUser.uFName}.",
                "Welcome",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information
            );
            this.Hide();
            string userRole = loggedInUser.uRole ?? string.Empty;

            if (userRole.Equals("Employee", StringComparison.OrdinalIgnoreCase))
            {
                Employee employee = _employeeRepository.getByUserId(loggedInUser.userID);
                string employeeRole = employee == null ? string.Empty : employee.ePosition ?? string.Empty;

                if (employeeRole.Equals("Admin", StringComparison.OrdinalIgnoreCase))
                {
                    Access.SignIn(Access.Admin, employee.employeeID, loggedInUser.userID);
                    ASUI dashboard =
                        new ASUI(
                            _equipmentService,
                            _requestService,
                            _reportService,
                            _userService,
                            _userRepository,
                            loggedInUser,
                            _borrowService,
                            employee.employeeID);
                    dashboard.FormClosed += delegate
                    {
                        Access.SignOut();
                        txtUsername.Clear();
                        txtPassword.Clear();
                        this.Show();
                    };
                    dashboard.Show();
                }
                else if (employeeRole.Equals("Staff", StringComparison.OrdinalIgnoreCase))
                {
                    Access.SignIn(Access.Staff, employee.employeeID, loggedInUser.userID);
                    SSUI staffDashboard =
                    new SSUI(
                        _equipmentService,
                        _requestService,
                        _userService,
                        loggedInUser,
                        _borrowService,
                        _reportService,
                        employee.employeeID);

                    staffDashboard.FormClosed += delegate
                    {
                        Access.SignOut();
                        txtUsername.Clear();
                        txtPassword.Clear();
                        this.Show();
                    };

                    staffDashboard.Show();
                }
                else
                {
                    MessageBox.Show(
                        "Employee record found, but no specific staff or admin role was assigned.",
                        "Access Notice",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning
                    );

                    this.Show();
                }

                return;
            }

            Access.SignIn(Access.Borrower, 0, loggedInUser.userID);

            BSUI userDashboard =
            new BSUI(
                loggedInUser,
                _equipmentService,
                _requestService,
                _userService);

                    userDashboard.FormClosed += delegate
                    {
                        Access.SignOut();
                        txtUsername.Clear();
                        txtPassword.Clear();
                        this.Show();
                    };

                    userDashboard.Show();
            
        }

        private void LblRegister_LinkClicked(
            object sender,
            LinkLabelLinkClickedEventArgs e)
        {
            using (Register registerForm =
                new Register(_authService))
            {
                Hide();

                registerForm.StartPosition =
                    FormStartPosition.CenterParent;

                registerForm.ShowDialog(this);
            }

            Show();
        }
    }
}