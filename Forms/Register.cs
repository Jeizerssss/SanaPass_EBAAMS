using SanaPass_EBAAMS.Interfaces;
using SanaPass_EBAAMS.Models;
using System;
using System.Windows.Forms;

namespace SanaPass_EBAAMS
{
    public partial class Register : Form
    {
        private readonly IAuthService _authService;
        private readonly Label _lblEmail = new Label { Text = "Email (optional):", AutoSize = true };
        private readonly TextBox _email = new TextBox();
        private readonly Label _lblContact = new Label { Text = "Contact No. (optional):", AutoSize = true };
        private readonly TextBox _contact = new TextBox();

        public Register()
        {
            InitializeComponent();
            AlignFields();
        }

        public Register(IAuthService authService)
            : this()
        {
            _authService = authService
                ?? throw new ArgumentNullException(nameof(authService));
        }

        // Spaces the fields so that no label overlaps the box above it.
        private void AlignFields()
        {
            PlaceSubtitle();

            foreach (var (label, box) in new[] { (_lblEmail, _email), (_lblContact, _contact) })
            {
                label.Font = lblPassword.Font;
                label.ForeColor = lblPassword.ForeColor;
                label.BackColor = lblPassword.BackColor;
                label.Left = lblPassword.Left;
                box.Font = txtBoxPassword.Font;
                box.BorderStyle = txtBoxPassword.BorderStyle;
                box.Left = txtBoxPassword.Left;
                box.Width = txtBoxPassword.Width;
                Controls.Add(label);
                Controls.Add(box);
            }

            var rows = new[]
            {
                (lblFName, txtBoxFName), (lblLName, txtBoxLName),
                (_lblEmail, _email), (_lblContact, _contact),
                (lblUsername, txtBoxUsername), (lblPassword, txtBoxPassword)
            };
            int top = lblSubtitle.Bottom + 14;

            foreach (var (label, box) in rows)
            {
                label.Top = top;
                box.Top = label.Bottom + 2;
                top = box.Bottom + 6;
            }

            // Grow the window first: anchored controls move when it resizes.
            int linkTop = top + 4;
            int buttonTop = linkTop + lblLogin.Height + 14;
            ClientSize = new System.Drawing.Size(ClientSize.Width,
                Math.Max(ClientSize.Height, buttonTop + btnRegister.Height + 20));
            pBoxLogin.Height = ClientSize.Height;
            lblAHA.Top = lblLogin.Top = linkTop;
            btnRegister.Top = buttonTop;
            SetTabOrder();
        }

        private void SetTabOrder()
        {
            var order = new Control[] { txtBoxFName, txtBoxLName, _email, _contact,
                txtBoxUsername, txtBoxPassword, btnRegister, lblLogin };

            for (int i = 0; i < order.Length; i++) order[i].TabIndex = i;
        }

        private void PlaceSubtitle()
        {
            lblSubtitle.AutoSize = true;
            lblSubtitle.Top = lblTitle.Bottom + 2;
            lblSubtitle.Left = lblTitle.Left + (lblTitle.Width - lblSubtitle.PreferredWidth) / 2;
        }

        private void Register_Load(object sender, EventArgs e)
        {
        }

        private void btnRegister_Click(object sender, EventArgs e)
        {
            string firstName = txtBoxFName.Text.Trim();
            string lastName = txtBoxLName.Text.Trim();
            string username = txtBoxUsername.Text.Trim();
            string password = txtBoxPassword.Text;

            if (string.IsNullOrWhiteSpace(firstName) ||
                string.IsNullOrWhiteSpace(lastName) ||
                string.IsNullOrWhiteSpace(username) ||
                string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show(
                    "Please fill in all required fields.",
                    "Validation Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                return;
            }

            if (password.Length < 8)
            {
                MessageBox.Show(
                    "The password must contain at least 8 characters.",
                    "Validation Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                return;
            }

            string email = _email.Text.Trim();

            if (email.Length > 0 && !email.Contains("@"))
            {
                MessageBox.Show(
                    "Enter a valid email, or leave it blank.",
                    "Validation Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                return;
            }

            User newUser = new User
            {
                username = username,
                password = password,
                uFName = firstName,
                uLName = lastName,
                uMName = string.Empty,
                uEmail = email,
                uContactNumber = _contact.Text.Trim(),
                uRole = "Borrower"
            };

            bool registered = _authService.register(newUser);

            if (!registered)
            {
                MessageBox.Show(
                    "Registration failed. The username may already exist.",
                    "Registration Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);

                return;
            }

            MessageBox.Show(
                "Registration successful. Wait for the administrator to approve your account.",
                "Registration Successful",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);

            DialogResult = DialogResult.OK;
            Close();
        }

        private void lblLogin_LinkClicked(
            object sender,
            LinkLabelLinkClickedEventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }

        private void lblRegister_Click(object sender, EventArgs e)
        {
        }

        
    }
}