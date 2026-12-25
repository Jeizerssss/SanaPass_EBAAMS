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
using SanaPass_EBAAMS.Interfaces;
using SanaPass_EBAAMS.Models;
using SanaPass_EBAAMS.Services;

namespace SanaPass_EBAAMS
{
    public partial class MaintenanceForm : Form
    {
        private IMaintenanceRepository _maintenanceRepository;
        private IEquipmentService _equipmentService;
        private ComboBox cmbEquipment;
        private ComboBox cmbStatus;
        private DateTimePicker dtpDate;
        private TextBox txtDescription;
        private Button btnSave;
        private Button btnCancel;

        public MaintenanceForm()
        {
            InitializeComponent();
            InitializeFormControls();
        }

        public MaintenanceForm(
            IMaintenanceRepository maintenanceRepository,
            IEquipmentService equipmentService) : this()
        {
            _maintenanceRepository = maintenanceRepository
                ?? throw new ArgumentNullException(nameof(maintenanceRepository));
            _equipmentService = equipmentService
                ?? throw new ArgumentNullException(nameof(equipmentService));
            LoadEquipment();
        }

        public bool DataChanged { get; private set; }

        private void InitializeFormControls()
        {
            Text = "Add Maintenance Record";

            cmbEquipment = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            dtpDate = new DateTimePicker { Format = DateTimePickerFormat.Short, Value = DateTime.Today };
            cmbStatus = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            cmbStatus.Items.AddRange(new object[] { "Under Maintenance", "In Progress", "Completed" });
            txtDescription = new TextBox { Multiline = true };
            btnSave = new Button { Text = "Save" };
            btnCancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel };
            btnSave.Click += btnSave_Click;
            btnCancel.Click += (sender, e) => Close();

            Theme.Dialog(this, "ADD MAINTENANCE",
                new (string, Control)[]
                {
                    ("Equipment", cmbEquipment), ("Date", dtpDate),
                    ("Status", cmbStatus), ("Description", txtDescription)
                },
                btnCancel, btnSave);
            cmbStatus.SelectedIndex = 0;
            AcceptButton = btnSave;
            CancelButton = btnCancel;
        }

        private void LoadEquipment()
        {
            try
            {
                cmbEquipment.DataSource = _equipmentService.getAllEquipment()
                    .Where(equipment => string.Equals(equipment.eStatus, "Available", StringComparison.OrdinalIgnoreCase))
                    .ToList();
                cmbEquipment.DisplayMember = "eName";
                cmbEquipment.ValueMember = "equipmentID";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Unable to load equipment: {ex.Message}", "Maintenance Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            if (_maintenanceRepository == null || _equipmentService == null)
            {
                MessageBox.Show("Maintenance services are unavailable.", "Save Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (cmbEquipment.SelectedValue == null || string.IsNullOrWhiteSpace(txtDescription.Text))
            {
                MessageBox.Show("Select equipment and enter a description.", "Validation Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                using (var scope = BorrowRules.Transaction())
                {
                    bool saved = _maintenanceRepository.add(new Maintenance
                    {
                        equipmentID = Convert.ToInt32(cmbEquipment.SelectedValue),
                        mDate = dtpDate.Value.Date,
                        mStatus = cmbStatus.SelectedItem.ToString(),
                        mDesc = txtDescription.Text.Trim()
                    });

                    if (!saved)
                    {
                        MessageBox.Show("The maintenance record was not saved.", "Save Error",
                            MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }

                    if ((string)cmbStatus.SelectedItem != "Completed")
                    {
                        var equipment = (Equipment)cmbEquipment.SelectedItem;
                        equipment.eStatus = "Under Maintenance";
                        _equipmentService.updateEquipmentDetails(equipment);
                    }

                    _equipmentService.logEquipmentEvent(
                        Convert.ToInt32(cmbEquipment.SelectedValue), "MAINTENANCE_RECORDED");

                    scope.Complete();
                }

                DataChanged = true;
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Unable to save maintenance record: {ex.Message}", "Save Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
