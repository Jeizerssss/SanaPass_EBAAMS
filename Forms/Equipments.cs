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
using MySql.Data.MySqlClient;
using SanaPass_EBAAMS.DataRepo;
using SanaPass_EBAAMS.Interfaces;
using SanaPass_EBAAMS.Models;

namespace SanaPass_EBAAMS.Forms
{
    public partial class Equipments : UserControl
    {
        private readonly IEquipmentService _equipmentService;
        private readonly IDbConnectionFactory _connectionFactory;
        private readonly bool _isAdmin;

        public Equipments()
        {
            InitializeComponent();
            _connectionFactory = new MySqlConnectionFactory();
        }

        public Equipments(IEquipmentService equipmentService, bool isAdmin)
            : this()
        {
            _isAdmin = isAdmin;
            _equipmentService = equipmentService
                ?? throw new ArgumentNullException(nameof(equipmentService));

            SetupEquipmentGrid();

            Theme.ListPage(this, "EQUIPMENT",
                new Control[] { txtBoxAEquipmentSearch, cmbAEquipmentFilterStatus, btnARefreshEquipment },
                dgvAEquipments,
                new Control[] { label1, lblATotalEquipment },
                new[] { btnCatAndLoc, btnAddEquipment, btnAEquipmentDetails });
            Theme.Button(btnAddEquipment, false);
            label1.Text = "Total equipment:";

            // Only administrators add equipment or manage categories and locations.
            btnCatAndLoc.Visible = isAdmin;
            btnAddEquipment.Visible = isAdmin;

            Theme.Placeholder(txtBoxAEquipmentSearch, "Enter search");
            cmbAEquipmentFilterStatus.Items.Clear();
            cmbAEquipmentFilterStatus.Items.AddRange(
                new object[] { "All Status", "Available", "Issued", "Under Maintenance", "Retired" });
            cmbAEquipmentFilterStatus.SelectedIndex = 0;
            txtBoxAEquipmentSearch.TextChanged += (sender, e) => ApplyFilters();
            cmbAEquipmentFilterStatus.SelectedIndexChanged += (sender, e) => ApplyFilters();

            LoadEquipmentData();
        }

        private void SetupEquipmentGrid()
        {
            dgvAEquipments.Columns.Clear();
            dgvAEquipments.AutoGenerateColumns = false;

            dgvAEquipments.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "equipmentID",
                DataPropertyName = "equipmentID",
                HeaderText = "ID",
                Visible = false
            });

            dgvAEquipments.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "eName",
                DataPropertyName = "eName",
                HeaderText = "Equipment Name",
                Width = 220,
                ReadOnly = true
            });

            dgvAEquipments.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "eStatus",
                DataPropertyName = "eStatus",
                HeaderText = "Status",
                Width = 120,
                ReadOnly = true
            });

            dgvAEquipments.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "eCondition",
                DataPropertyName = "eCondition",
                HeaderText = "Condition",
                Width = 110,
                ReadOnly = true
            });

            dgvAEquipments.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "categoryID",
                DataPropertyName = "categoryID",
                HeaderText = "Category"
            });

            dgvAEquipments.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "locationID",
                DataPropertyName = "locationID",
                HeaderText = "Location"
            });

            dgvAEquipments.CellFormatting += (sender, e) =>
            {
                if (e.RowIndex < 0 || !(e.Value is int id)) return;
                string column = dgvAEquipments.Columns[e.ColumnIndex].Name;
                var names = column == "categoryID" ? _categoryNames
                    : column == "locationID" ? _locationNames : null;

                if (names != null && names.TryGetValue(id, out string name))
                {
                    e.Value = name;
                    e.FormattingApplied = true;
                }
            };
        }

        private List<Equipment> _items = new List<Equipment>();
        private Dictionary<int, string> _categoryNames = new Dictionary<int, string>();
        private Dictionary<int, string> _locationNames = new Dictionary<int, string>();

        private void ApplyFilters()
        {
            string search = txtBoxAEquipmentSearch.Text.Trim();
            if (search == "Enter search") search = string.Empty;
            string status = cmbAEquipmentFilterStatus.SelectedItem as string;

            var filtered = _items.Where(item =>
                    (search.Length == 0 ||
                     item.eName.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0) &&
                    (status == null || status == "All Status" || item.eStatus == status))
                .ToList();

            dgvAEquipments.DataSource = filtered;
            lblATotalEquipment.Text = filtered.Count.ToString();
        }

        public void LoadEquipmentData()
        {
            if (_equipmentService == null)
            {
                return;
            }

            try
            {
                _items = _equipmentService.getAllEquipment().ToList();
                _categoryNames = new CategoryRepository(_connectionFactory)
                    .getAll().ToDictionary(c => c.categoryID, c => c.cName);
                _locationNames = new LocationRepository(_connectionFactory)
                    .getAll().ToDictionary(l => l.locationID, l => l.lName);
                ApplyFilters();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Failed to load equipment data: {ex.Message}",
                    "Database Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void btnAEquipmentDetails_Click(object sender, EventArgs e)
        {
            if (dgvAEquipments.SelectedRows.Count == 0)
            {
                MessageBox.Show("Please select an equipment item first.", "Notice", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            int selectedId = Convert.ToInt32(dgvAEquipments.SelectedRows[0].Cells["equipmentID"].Value);

            using (ViewEquipmentForm detailsForm =
            new ViewEquipmentForm(selectedId, _equipmentService, _isAdmin))
            {
                detailsForm.StartPosition = FormStartPosition.CenterParent;
                detailsForm.ShowDialog(this);

                if (detailsForm.DataChanged)
                {
                    LoadEquipmentData();
                }
            }
        }

        private void btnAddEquipment_Click(object sender, EventArgs e)
        {
            using (AddEquipmentForm addForm =
            new AddEquipmentForm(_equipmentService))
            {
                addForm.StartPosition = FormStartPosition.CenterParent;
                addForm.ShowDialog(this);

                if (addForm.DataChanged)
                {
                    LoadEquipmentData();
                }
            }
        }

        private void btnARefreshEquipment_Click(object sender, EventArgs e)
        {
            LoadEquipmentData();
        }

        private void btnCatAndLoc_Click(object sender, EventArgs e)
        {
            using (var form = new CatAndLocForm())
            {
                form.StartPosition = FormStartPosition.CenterParent;
                form.ShowDialog(this);
            }
        }

    }
}