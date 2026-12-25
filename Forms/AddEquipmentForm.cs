using SanaPass_EBAAMS.Helpers;
using System.Linq;
using SanaPass_EBAAMS.DataRepo;
using System;
using System.Windows.Forms;
using SanaPass_EBAAMS.Interfaces;
using SanaPass_EBAAMS.Models;

namespace SanaPass_EBAAMS.Forms
{
    public partial class AddEquipmentForm : Form
    {
        private readonly IEquipmentService _equipmentService;

        public AddEquipmentForm()
        {
            InitializeComponent();
            Theme.Dialog(this, "ADD EQUIPMENT",
                new (string, Control)[]
                {
                    ("Name", textBoxName), ("Description", textBoxEquipmentDescription),
                    ("Category", comboBoxCategory), ("Location", comboBoxLocation)
                },
                btnSave);
            LoadLookupData();
        }

        public AddEquipmentForm(IEquipmentService equipmentService)
            : this()
        {
            _equipmentService = equipmentService
                ?? throw new ArgumentNullException(nameof(equipmentService));
        }

        public bool DataChanged { get; set; }

        private void LoadLookupData()
        {
            var connectionFactory = new MySqlConnectionFactory();

            comboBoxCategory.DropDownStyle = ComboBoxStyle.DropDownList;
            comboBoxCategory.DisplayMember = "cName";
            comboBoxCategory.ValueMember = "categoryID";
            comboBoxCategory.DataSource = new CategoryRepository(connectionFactory).getAll().ToList();

            comboBoxLocation.DropDownStyle = ComboBoxStyle.DropDownList;
            comboBoxLocation.DisplayMember = "lName";
            comboBoxLocation.ValueMember = "locationID";
            comboBoxLocation.DataSource = new LocationRepository(connectionFactory).getAll().ToList();
        }

        private void btnSave_Click(object sender, EventArgs e)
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

            if (string.IsNullOrWhiteSpace(textBoxName.Text))
            {
                MessageBox.Show(
                    "Equipment name cannot be empty.",
                    "Validation Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                return;
            }

            if (comboBoxCategory.SelectedValue == null || comboBoxLocation.SelectedValue == null)
            {
                MessageBox.Show(
                    "Add at least one category and location first.",
                    "Validation Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                return;
            }

            Equipment equipment = new Equipment
            {
                eName = textBoxName.Text.Trim(),
                eDesc = textBoxEquipmentDescription.Text.Trim(),
                categoryID = Convert.ToInt32(comboBoxCategory.SelectedValue),
                locationID = Convert.ToInt32(comboBoxLocation.SelectedValue),
                eStatus = "Available",
                eCondition = "Good"
            };

            try
            {
                bool added = _equipmentService.registerEquipment(equipment);

                if (!added)
                {
                    MessageBox.Show(
                        "The equipment could not be added.",
                        "Save Error",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);

                    return;
                }

                DataChanged = true;
                DialogResult = DialogResult.OK;

                MessageBox.Show(
                    "Equipment added successfully.",
                    "Success",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Error saving equipment: {ex.Message}",
                    "Application Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }
    }
}
