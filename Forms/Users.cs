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
using SanaPass_EBAAMS.Models;
using SanaPass_EBAAMS.Services;
using SanaPass_EBAAMS.Interfaces;
using SanaPass_EBAAMS.DataRepo;

namespace SanaPass_EBAAMS.Forms
{
    public partial class Users : UserControl
    {
        private readonly IUserRepository _userRepository;
        private List<User> _users = new List<User>();

        public Users()
            : this(new UserRepository(new MySqlConnectionFactory()))
        {
        }

        public Users(IUserRepository userRepository)
        {
            InitializeComponent();

            _userRepository =
                userRepository
                ?? throw new ArgumentNullException(nameof(userRepository));

            SetupUsersGrid();

            txtBoxUsersSearch.TextChanged += txtBoxUsersSearch_TextChanged;
            cmbUsersFilter.SelectedIndexChanged += txtBoxUsersSearch_TextChanged;

            var btnManageUser = new Button { Text = "Edit / Approve" };
            btnManageUser.Click += btnManageUser_Click;

            Theme.ListPage(this, "USERS",
                new Control[] { txtBoxUsersSearch, cmbUsersFilter, btnARefreshUsers },
                dgvUsers,
                new Control[] { label1, lblATotalUsers },
                new[] { btnManageUser, btnAddUser, btnUsersDetails });
            Theme.Button(btnManageUser, false);
            Theme.Placeholder(txtBoxUsersSearch, "Enter search");

            // Short columns give up room so emails and numbers can be read.
            foreach (var (column, weight) in new[]
            {
                ("userID", 40), ("username", 110), ("uFName", 95), ("uLName", 95),
                ("uEmail", 160), ("uContactNumber", 125), ("uRole", 75), ("uStatus", 70)
            })
            {
                dgvUsers.Columns[column].FillWeight = weight;
            }

            LoadUsers();
        }

        private void btnManageUser_Click(object sender, EventArgs e)
        {
            User user = dgvUsers.CurrentRow?.DataBoundItem as User;

            if (user == null)
            {
                MessageBox.Show("Select a user first.", "No Selection",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (var dialog = new ManageUserForm(user, _userRepository))
            {
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    LoadUsers();
                }
            }
        }

        private void SetupUsersGrid()
        {
            dgvUsers.Columns.Clear();
            dgvUsers.AutoGenerateColumns = false;

            dgvUsers.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "userID",
                DataPropertyName = "userID",
                HeaderText = "ID",
                Width = 60,
                ReadOnly = true
            });

            dgvUsers.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "username",
                DataPropertyName = "username",
                HeaderText = "Username",
                Width = 120,
                ReadOnly = true
            });

            dgvUsers.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "uFName",
                DataPropertyName = "uFName",
                HeaderText = "First Name",
                Width = 130,
                ReadOnly = true
            });

            dgvUsers.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "uLName",
                DataPropertyName = "uLName",
                HeaderText = "Last Name",
                Width = 130,
                ReadOnly = true
            });

            dgvUsers.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "uEmail",
                DataPropertyName = "EmailDisplay",
                HeaderText = "Email",
                Width = 180,
                ReadOnly = true
            });

            dgvUsers.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "uContactNumber",
                DataPropertyName = "ContactDisplay",
                HeaderText = "Contact",
                Width = 110,
                ReadOnly = true
            });

            dgvUsers.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "uRole",
                DataPropertyName = "RoleDisplay",
                HeaderText = "Role",
                Width = 100,
                ReadOnly = true
            });

            dgvUsers.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "uStatus",
                DataPropertyName = "uStatus",
                HeaderText = "Status",
                Width = 90,
                ReadOnly = true
            });
        }

        private void btnUsersDetails_Click(object sender, EventArgs e)
        {
            User user = dgvUsers.CurrentRow?.DataBoundItem as User;

            if (user == null)
            {
                MessageBox.Show(
                    "Select a user first.",
                    "No Selection",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                return;
            }

            ShowDetails(user);
        }

        private void ShowDetails(User user)
        {
            using (var dialog = BuildDetails(user))
            {
                dialog.ShowDialog(this);
            }
        }

        private static Form BuildDetails(User user)
        {
            var dialog = new Form { Text = "User Details" };
            var close = new Button { Text = "Close", DialogResult = DialogResult.Cancel };
            string name = string.Join(" ", new[] { user.uFName, user.uMName, user.uLName }
                .Where(part => !string.IsNullOrWhiteSpace(part)));

            Theme.Dialog(dialog, "USER DETAILS",
                new (string, Control)[]
                {
                    ("User ID", new Label { Text = user.userID.ToString() }),
                    ("Username", new Label { Text = user.username }),
                    ("Name", new Label { Text = name }),
                    ("Email", new Label { Text = user.EmailDisplay }),
                    ("Contact number", new Label { Text = user.ContactDisplay }),
                    ("Role", new Label { Text = user.RoleDisplay }),
                    ("Status", new Label { Text = user.uStatus })
                },
                close);
            dialog.CancelButton = close;
            return dialog;
        }

        private void btnAddUser_Click(object sender, EventArgs e)
        {
            using (var registerForm = new Register(new AuthService(_userRepository)))
            {
                registerForm.StartPosition = FormStartPosition.CenterParent;

                if (registerForm.ShowDialog(this) == DialogResult.OK)
                {
                    LoadUsers();
                }
            }
        }

        private void btnARefreshUsers_Click(object sender, EventArgs e)
        {
            LoadUsers();
        }

        private void LoadUsers()
        {
            try
            {
                _users = _userRepository.getAll().ToList();

                var positions = new EmployeeRepository(new MySqlConnectionFactory())
                    .getAll()
                    .GroupBy(employee => employee.userID)
                    .ToDictionary(group => group.Key, group => group.First().ePosition);

                foreach (var user in _users)
                {
                    positions.TryGetValue(user.userID, out string position);
                    user.RoleDisplay = user.RoleName(position);
                }

                var roles = _users
                    .Select(user => user.RoleDisplay)
                    .Where(role => !string.IsNullOrWhiteSpace(role))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(role => role)
                    .ToList();

                string selectedRole = cmbUsersFilter.SelectedItem as string;

                cmbUsersFilter.Items.Clear();
                cmbUsersFilter.Items.Add("All Roles");
                cmbUsersFilter.Items.AddRange(roles.Cast<object>().ToArray());

                cmbUsersFilter.SelectedItem =
                    selectedRole != null && cmbUsersFilter.Items.Contains(selectedRole)
                        ? selectedRole
                        : "All Roles";

                ApplyFilters();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Unable to load users: {ex.Message}",
                    "User List Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void ApplyFilters()
        {
            if (dgvUsers == null)
            {
                return;
            }

            string search = txtBoxUsersSearch.Text.Trim();

            if (search == "Enter search")
            {
                search = string.Empty;
            }

            string selectedRole = cmbUsersFilter.SelectedItem as string;

            var filtered = _users
                .Where(user =>
                    (string.IsNullOrEmpty(search) ||
                     (user.username ?? string.Empty)
                         .IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0 ||
                     (user.uFName ?? string.Empty)
                         .IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0 ||
                     (user.uLName ?? string.Empty)
                         .IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0 ||
                     user.userID.ToString().Contains(search)) &&
                    (string.IsNullOrEmpty(selectedRole) ||
                     selectedRole == "All Roles" ||
                     user.RoleDisplay == selectedRole))
                .ToList();

            dgvUsers.DataSource = filtered;
            lblATotalUsers.Text = filtered.Count.ToString();
        }

        private void txtBoxUsersSearch_TextChanged(object sender, EventArgs e)
        {
            ApplyFilters();
        }
    }
}
