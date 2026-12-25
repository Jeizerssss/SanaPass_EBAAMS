using SanaPass_EBAAMS.Helpers;
using SanaPass_EBAAMS.Interfaces;
using SanaPass_EBAAMS.Models;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace SanaPass_EBAAMS.Forms
{
    public partial class BrowseCatalog : UserControl
    {
        private readonly IEquipmentService _equipmentService;
        private IRequestService _requestService;
        private User _currentUser;

        private TextBox txtSearch;
        private TextBox txtPurpose;
        private DateTimePicker dtpBorrow;
        private Button btnSearch;
        private Button btnRefresh;
        private Button btnRequest;
        private DataGridView dgvCatalog;
        
        public BrowseCatalog()
        {
            InitializeInterface();
        }

        public BrowseCatalog(IEquipmentService equipmentService)
            : this()
        {
            _equipmentService = equipmentService
                ?? throw new ArgumentNullException(nameof(equipmentService));

            LoadCatalog();
        }

        public BrowseCatalog(
            IEquipmentService equipmentService,
            IRequestService requestService,
            User currentUser)
            : this(equipmentService)
        {
            _requestService = requestService
                ?? throw new ArgumentNullException(nameof(requestService));
            _currentUser = currentUser
                ?? throw new ArgumentNullException(nameof(currentUser));
        }

        private void InitializeInterface()
        {
            Dock = DockStyle.Fill;

            txtSearch = new TextBox();
            txtPurpose = new TextBox();
            dtpBorrow = new DateTimePicker
            {
                Format = DateTimePickerFormat.Short,
                MinDate = DateTime.Today,
                Value = DateTime.Today
            };
            var lblBorrow = new Label { Text = "Borrow date:" };
            btnSearch = new Button { Text = "Search" };
            btnRefresh = new Button { Text = "Refresh" };
            btnRequest = new Button { Text = "Request Selected" };
            dgvCatalog = new DataGridView { AutoGenerateColumns = false, MultiSelect = false };

            btnRefresh.Click += btnRefresh_Click;
            btnSearch.Click += btnSearch_Click;
            btnRequest.Click += btnRequest_Click;
            txtSearch.KeyDown += txtSearch_KeyDown;

            ConfigureGrid();

            Theme.ListPage(this, "EQUIPMENT CATALOG",
                new Control[] { txtSearch, btnSearch, btnRefresh },
                dgvCatalog,
                new Control[] { lblBorrow, dtpBorrow, txtPurpose },
                new[] { btnRequest });

            Theme.Button(btnRequest, false);
            txtPurpose.BorderStyle = BorderStyle.FixedSingle;
            txtPurpose.AutoSize = false;
            txtPurpose.ForeColor = Color.Black;
            txtPurpose.BackColor = Color.White;
            txtPurpose.Size = new Size(360, 28);
            dtpBorrow.Width = 120;
            dtpBorrow.Anchor = AnchorStyles.Left;
            Theme.Placeholder(txtSearch, "Search equipment...");
            Theme.Placeholder(txtPurpose, "Purpose for borrowing");
        }

        private void ConfigureGrid()
        {
            dgvCatalog.Columns.Clear();

            dgvCatalog.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "equipmentID",
                DataPropertyName = "equipmentID",
                HeaderText = "ID",
                Visible = false
            });

            dgvCatalog.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "eName",
                DataPropertyName = "eName",
                HeaderText = "Equipment Name"
            });

            dgvCatalog.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "eDesc",
                DataPropertyName = "eDesc",
                HeaderText = "Description"
            });

            dgvCatalog.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "eStatus",
                DataPropertyName = "eStatus",
                HeaderText = "Status"
            });

            dgvCatalog.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "eCondition",
                DataPropertyName = "eCondition",
                HeaderText = "Condition"
            });
        }

        private void LoadCatalog()
        {
            if (_equipmentService == null)
            {
                return;
            }

            try
            {
                string keyword = txtSearch.Text.Trim();
                if (keyword == "Search equipment...")
                {
                    keyword = string.Empty;
                }

                IEnumerable<Equipment> equipment =
                    _equipmentService.searchAvailableEquipment(keyword);

                dgvCatalog.DataSource = equipment
                    .Where(item =>
                        string.Equals(
                            item.eStatus,
                            "Available",
                            StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Unable to load equipment catalog: {ex.Message}",
                    "Catalog Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void btnSearch_Click(
            object sender,
            EventArgs e)
        {
            LoadCatalog();
        }

        private void btnRefresh_Click(
            object sender,
            EventArgs e)
        {
            txtSearch.Text = "Search equipment...";
            LoadCatalog();
        }

        private void btnRequest_Click(object sender, EventArgs e)
        {
            if (_currentUser == null || _requestService == null)
            {
                MessageBox.Show(
                    "Borrowing services are unavailable.",
                    "Request Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                return;
            }

            if (dgvCatalog.CurrentRow == null ||
                !(dgvCatalog.CurrentRow.DataBoundItem is Equipment equipment))
            {
                MessageBox.Show(
                    "Select an equipment item first.",
                    "No Selection",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }

            if (string.IsNullOrWhiteSpace(txtPurpose.Text) || txtPurpose.Text == "Purpose for borrowing")
            {
                MessageBox.Show(
                    "Enter the purpose for borrowing.",
                    "Validation Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                txtPurpose.Focus();
                return;
            }

            try
            {
                bool created = _requestService.createRequest(new Request
                {
                    userID = _currentUser.userID,
                    equipmentID = equipment.equipmentID,
                    rLocation = equipment.locationID.ToString(),
                    rDesc = txtPurpose.Text.Trim(),
                    rDate = dtpBorrow.Value.Date
                });

                if (!created)
                {
                    MessageBox.Show(
                        "The request could not be saved.",
                        "Request Error",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                    return;
                }

                MessageBox.Show(
                    "Borrow request submitted.",
                    "Request Submitted",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                txtPurpose.Text = "Purpose for borrowing";
                dtpBorrow.Value = DateTime.Today;
                LoadCatalog();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Unable to submit the request: {ex.Message}",
                    "Request Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void txtSearch_KeyDown(
            object sender,
            KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                LoadCatalog();
            }
        }

        private void txtBoxEquipmentSearch_TextChanged(object sender, EventArgs e)
        {

        }

        private void dgvEquipmentList_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {

        }
    }
}
