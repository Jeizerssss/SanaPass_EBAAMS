using SanaPass_EBAAMS.Services;
using SanaPass_EBAAMS.Helpers;
using SanaPass_EBAAMS.DataRepo;
using SanaPass_EBAAMS.Interfaces;
using SanaPass_EBAAMS.Models;
using System;
using System.Drawing;
using System.Windows.Forms;

namespace SanaPass_EBAAMS.Forms
{
    // Lets an administrator edit an account's details, status and role.
    public class ManageUserForm : Form
    {
        private readonly User _user;
        private readonly IUserRepository _userRepository;
        private readonly ComboBox _status = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly ComboBox _role = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };

        private readonly TextBox _first = new TextBox();
        private readonly TextBox _middle = new TextBox();
        private readonly TextBox _last = new TextBox();
        private readonly TextBox _email = new TextBox();
        private readonly TextBox _contact = new TextBox();
        private readonly TextBox _password = new TextBox { UseSystemPasswordChar = true };

        public ManageUserForm(User user, IUserRepository userRepository)
        {
            _user = user ?? throw new ArgumentNullException(nameof(user));
            _userRepository = userRepository ?? throw new ArgumentNullException(nameof(userRepository));

            Text = "Manage " + user.username;

            _status.Items.AddRange(new object[] { "Pending", "Active", "Inactive" });
            _role.Items.AddRange(new object[] { "Borrower", "Staff", "Admin" });

            var save = new Button { Text = "Save" };
            var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel };
            save.Click += Save;
            Theme.Dialog(this, user.username,
                new (string, Control)[]
                {
                    ("First name", _first), ("Middle name", _middle), ("Last name", _last),
                    ("Email", _email), ("Contact number", _contact),
                    ("Status", _status), ("Role", _role),
                    ("New password", _password)
                },
                cancel, save);
            _first.Text = user.uFName;
            _middle.Text = user.uMName;
            _last.Text = user.uLName;
            _email.Text = user.HasNoEmail ? string.Empty : user.uEmail;
            _contact.Text = user.HasNoContact ? string.Empty : user.uContactNumber;
            // Opening a pending account offers to approve it; others keep their status.
            _status.SelectedItem = user.uStatus == "Inactive" ? "Inactive" : "Active";
            _role.SelectedItem = CurrentRole();
            AcceptButton = save;
            CancelButton = cancel;
        }

        private string CurrentRole()
        {
            if (!string.Equals(_user.uRole, "Employee", StringComparison.OrdinalIgnoreCase))
            {
                return "Borrower";
            }

            Employee employee = new EmployeeRepository(new MySqlConnectionFactory()).getByUserId(_user.userID);

            return string.Equals(employee?.ePosition, "Admin", StringComparison.OrdinalIgnoreCase)
                ? "Admin"
                : "Staff";
        }

        private void Save(object sender, EventArgs e)
        {
            string role = (string)_role.SelectedItem;

            // Checked before anything is saved, so no admin can lock themselves out.
            if (_user.userID == Access.UserID &&
                (role != "Admin" || (string)_status.SelectedItem != "Active"))
            {
                MessageBox.Show("You cannot deactivate or change the role of your own account.",
                    "Not Allowed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Left blank, the current password is kept.
            if (_password.Text.Length > 0 && _password.Text.Length < 8)
            {
                MessageBox.Show("A new password needs at least 8 characters.", "Validation Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(_first.Text) || string.IsNullOrWhiteSpace(_last.Text) ||
                (!string.IsNullOrWhiteSpace(_email.Text) && !_email.Text.Contains("@")))
            {
                MessageBox.Show("Enter a first and last name. Email must be valid or left blank.", "Validation Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _user.uFName = _first.Text.Trim();
            _user.uMName = _middle.Text.Trim();
            _user.uLName = _last.Text.Trim();
            _user.uEmail = _email.Text.Trim();
            _user.uContactNumber = _contact.Text.Trim();

            if (role != "Borrower")
            {
                var employees = new EmployeeRepository(new MySqlConnectionFactory());
                Employee employee = employees.getByUserId(_user.userID);

                if (employee == null)
                {
                    employees.add(new Employee { userID = _user.userID, ePosition = role });
                }
                else
                {
                    employee.ePosition = role;
                    employees.update(employee);
                }
            }

            // The employee row is kept on demotion because transaction logs refer to it.
            _user.uRole = role == "Borrower" ? "Borrower" : "Employee";
            _user.uStatus = (string)_status.SelectedItem;

            if (!new UserService(_userRepository).manageAccount(_user, _password.Text))
            {
                MessageBox.Show("The account could not be updated.", "Update Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            DialogResult = DialogResult.OK;
        }
    }
}
