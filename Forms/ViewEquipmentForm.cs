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
    public partial class ViewEquipmentForm : Form
    {
        private readonly int _equipmentID;
        private readonly IEquipmentService _equipmentService;
        private Equipment _equipment;
        private readonly bool _isAdmin;
        public bool DataChanged { get; set; } = false;

        public ViewEquipmentForm()
        {
            InitializeComponent();
            btnDelete.Click += btnDelete_Click;
            btnDelete.Text = "Retire";
            Theme.Dialog(this, "EQUIPMENT DETAILS",
                new (string, Control)[]
                {
                    ("ID", txtEquipmentID), ("Name", textName), ("Description", textEquipmentDescription),
                    ("Category", textCategory), ("Location", textLocation),
                    ("Status", textStatus), ("Condition", textCondition)
                },
                btnBack, btnDelete, btnEdit);
        }

        public ViewEquipmentForm(
            int equipmentID,
            IEquipmentService equipmentService,
            bool isAdmin)
            : this()
        {
            _isAdmin = isAdmin;

            if (!isAdmin)
            {
                // Staff update status and condition only; retiring is an admin action.
                btnDelete.Visible = false;
                btnBack.Location = btnDelete.Location;
            }

            _equipmentID = equipmentID;
            _equipmentService = equipmentService
                ?? throw new ArgumentNullException(nameof(equipmentService));

            LoadEquipmentDetails(_equipmentID);
        }

        private void LoadEquipmentDetails(int id)
        {
            try
            {
                if (_equipmentService == null)
                {
                    MessageBox.Show(
                        "The equipment service is not available.",
                        "Application Error",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);

                    return;
                }

                _equipment = _equipmentService.getEquipmentById(id);

                if (_equipment == null)
                {
                    MessageBox.Show(
                        "The equipment record could not be found.",
                        "Not Found",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);

                    return;
                }

                txtEquipmentID.Text = _equipment.equipmentID.ToString();
                textName.Text = _equipment.eName;
                textEquipmentDescription.Text = _equipment.eDesc;
                textCategory.Text = new CategoryRepository(new MySqlConnectionFactory())
                    .getById(_equipment.categoryID)?.cName;
                textLocation.Text = new LocationRepository(new MySqlConnectionFactory())
                    .getById(_equipment.locationID)?.lName;
                textStatus.Text = _equipment.eStatus;
                textCondition.Text = _equipment.eCondition;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Error loading equipment details: {ex.Message}",
                    "Application Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void btnEdit_Click(object sender, EventArgs e)
        {
            if (_equipment == null)
            {
                MessageBox.Show("Equipment details are not loaded.", "Edit Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            using (var editForm = new Form { Text = "Edit Equipment" })
            {
                var nameBox = new TextBox { Text = _equipment.eName };
                var descriptionBox = new TextBox { Text = _equipment.eDesc, Multiline = true };
                var statusBox = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
                statusBox.Items.AddRange(new object[] { "Available", "Issued", "Under Maintenance", "Retired" });
                if (!_isAdmin) statusBox.Items.Remove("Retired");
                if (!statusBox.Items.Contains(_equipment.eStatus)) statusBox.Items.Add(_equipment.eStatus);
                var conditionBox = new TextBox { Text = _equipment.eCondition };
                var saveButton = new Button { Text = "Save", DialogResult = DialogResult.OK };
                var cancelButton = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel };
                Theme.Dialog(editForm, "EDIT EQUIPMENT",
                    _isAdmin
                        ? new (string, Control)[]
                        {
                            ("Name", nameBox), ("Description", descriptionBox),
                            ("Status", statusBox), ("Condition", conditionBox)
                        }
                        : new (string, Control)[] { ("Status", statusBox), ("Condition", conditionBox) },
                    cancelButton, saveButton);
                statusBox.SelectedItem = _equipment.eStatus;
                editForm.AcceptButton = saveButton;
                editForm.CancelButton = cancelButton;

                if (editForm.ShowDialog(this) != DialogResult.OK) return;
                if (string.IsNullOrWhiteSpace(nameBox.Text))
                {
                    MessageBox.Show("Equipment name cannot be empty.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                try
                {
                    var edited = _equipmentService.getEquipmentById(_equipmentID);
                    edited.eName = _isAdmin ? nameBox.Text.Trim() : edited.eName;
                    edited.eDesc = _isAdmin ? descriptionBox.Text.Trim() : edited.eDesc;
                    edited.eStatus = statusBox.SelectedItem.ToString();
                    edited.eCondition = conditionBox.Text.Trim();

                    if (!_equipmentService.updateEquipmentDetails(edited))
                    {
                        MessageBox.Show("No equipment record was updated.", "Edit Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    DataChanged = true;
                    LoadEquipmentDetails(_equipmentID);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Unable to update equipment: {ex.Message}", "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            DialogResult confirmResult = MessageBox.Show(
                "Retire this equipment item? It can no longer be borrowed, and its history is kept.",
                "Confirm Retirement",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (confirmResult != DialogResult.Yes)
            {
                return;
            }

            try
            {
                bool deleted =
                    _equipmentService.retireEquipment(_equipmentID);

                if (!deleted)
                {
                    MessageBox.Show(
                        "The equipment could not be retired.",
                        "Delete Error",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);

                    return;
                }

                DataChanged = true;

                MessageBox.Show(
                    "Equipment retired.",
                    "Success",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Error deleting equipment: {ex.Message}",
                    "Application Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void btnDelete_Click_1(object sender, EventArgs e)
        {

        }

        private void btnBack_Click(object sender, EventArgs e)
        {
            Close();
        }
    }
}