using SanaPass_EBAAMS.Services;
using SanaPass_EBAAMS.Helpers;
using SanaPass_EBAAMS.DataRepo;
using SanaPass_EBAAMS.Models;
using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace SanaPass_EBAAMS.Forms
{
    public partial class CatAndLocForm : Form
    {
        private readonly MySqlConnectionFactory _connectionFactory = new MySqlConnectionFactory();
        private readonly CategoryRepository _categories;
        private readonly LocationRepository _locations;
        private readonly CategoryService _categoryService;
        private readonly LocationService _locationService;
        private DataGridView _activeGrid;

        public CatAndLocForm()
        {
            InitializeComponent();

            _categories = new CategoryRepository(_connectionFactory);
            _locations = new LocationRepository(_connectionFactory);
            _categoryService = new CategoryService(_categories);
            _locationService = new LocationService(_locations);
            _activeGrid = dgvCategory;

            SetupGrid(dgvCategory, "cName", "cDesc");
            SetupGrid(dgvLocation, "lName", "lDesc");

            BuildLayout();
            Load += (sender, e) => LoadData();
        }

        private void BuildLayout()
        {
            var btnAdd = new Button { Text = "Add" };
            btnAdd.Click += btnAdd_Click;

            AutoScaleMode = AutoScaleMode.None;
            Controls.Clear();
            Text = "Categories and Locations";
            BackColor = Color.White;
            Font = Theme.Body;
            ClientSize = new Size(760, 500);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;

            var lists = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, Padding = new Padding(8) };
            lists.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            lists.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            lists.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
            lists.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            lists.Controls.Add(new Label { Text = "Categories", Font = Theme.Bold, AutoSize = true }, 0, 0);
            lists.Controls.Add(new Label { Text = "Locations", Font = Theme.Bold, AutoSize = true }, 1, 0);
            Theme.Grid(dgvCategory);
            Theme.Grid(dgvLocation);
            lists.Controls.Add(dgvCategory, 0, 1);
            lists.Controls.Add(dgvLocation, 1, 1);

            var buttons = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 58,
                FlowDirection = FlowDirection.RightToLeft,
                Padding = new Padding(8)
            };

            foreach (var button in new[] { btnBack, btnDelete, btnEdit, btnAdd })
            {
                Theme.Button(button, false);
                buttons.Controls.Add(button);
            }

            Controls.Add(lists);
            Controls.Add(buttons);
            lists.BringToFront();
        }

        // Add, Edit and Delete act on whichever list was clicked last.
        private void SetupGrid(DataGridView grid, string nameProperty, string descriptionProperty)
        {
            grid.AutoGenerateColumns = false;
            grid.ReadOnly = true;
            grid.AllowUserToAddRows = false;
            grid.RowHeadersVisible = false;
            grid.MultiSelect = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameProperty, HeaderText = "Name" });
            grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = descriptionProperty, HeaderText = "Description" });
            grid.Enter += (sender, e) => _activeGrid = grid;
        }

        private void LoadData()
        {
            dgvCategory.DataSource = _categories.getAll().OrderBy(item => item.cName).ToList();
            dgvLocation.DataSource = _locations.getAll().OrderBy(item => item.lName).ToList();
        }

        private void btnAdd_Click(object sender, EventArgs e)
        {
            if (_activeGrid == dgvCategory)
            {
                using (var dialog = new EditCategory())
                {
                    if (dialog.ShowDialog(this) != DialogResult.OK) return;
                    _categoryService.createCategory(new Category { cName = dialog.EnteredName, cDesc = dialog.EnteredDescription });
                }
            }
            else
            {
                using (var dialog = new EditLocation())
                {
                    if (dialog.ShowDialog(this) != DialogResult.OK) return;
                    _locationService.createLocation(new Location { lName = dialog.EnteredName, lDesc = dialog.EnteredDescription });
                }
            }

            LoadData();
        }

        private void btnEdit_Click(object sender, EventArgs e)
        {
            if (_activeGrid.CurrentRow?.DataBoundItem is Category category)
            {
                using (var dialog = new EditCategory(category.cName, category.cDesc))
                {
                    if (dialog.ShowDialog(this) != DialogResult.OK) return;
                    category.cName = dialog.EnteredName;
                    category.cDesc = dialog.EnteredDescription;
                    _categoryService.updateCategory(category);
                }
            }
            else if (_activeGrid.CurrentRow?.DataBoundItem is Location location)
            {
                using (var dialog = new EditLocation(location.lName, location.lDesc))
                {
                    if (dialog.ShowDialog(this) != DialogResult.OK) return;
                    location.lName = dialog.EnteredName;
                    location.lDesc = dialog.EnteredDescription;
                    _locationService.updateLocation(location);
                }
            }

            LoadData();
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            var equipment = new EquipmentRepository(_connectionFactory);
            var category = _activeGrid.CurrentRow?.DataBoundItem as Category;
            var location = _activeGrid.CurrentRow?.DataBoundItem as Location;

            if (category == null && location == null)
            {
                return;
            }

            // The database cascades deletes to equipment, so only unused entries may be removed.
            bool inUse = category != null
                ? equipment.getByCategory(category.categoryID).Any()
                : equipment.getByLocation(location.locationID).Any();

            if (inUse)
            {
                MessageBox.Show("Equipment still uses this entry, so it cannot be deleted.", "Delete Blocked",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (MessageBox.Show($"Delete \"{category?.cName ?? location.lName}\"?", "Confirm Delete",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            {
                return;
            }

            if (category != null)
            {
                _categoryService.removeCategory(category.categoryID);
            }
            else
            {
                _locationService.removeLocation(location.locationID);
            }

            LoadData();
        }

        private void btnBack_Click(object sender, EventArgs e)
        {
            Close();
        }
    }
}
