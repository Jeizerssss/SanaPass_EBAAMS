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

namespace SanaPass_EBAAMS.Forms
{
    public partial class EditLocation : Form
    {
        public EditLocation()
        {
            InitializeComponent();
            Theme.Dialog(this, "LOCATION DETAILS",
                new (string, Control)[] { ("Name", textBoxLocationName), ("Description", textBoxLocationDesc) },
                btnSave);
            btnSave.Click += btnSave_Click;
            AcceptButton = btnSave;
            StartPosition = FormStartPosition.CenterParent;
        }

        public EditLocation(string name, string description) : this()
        {
            textBoxLocationName.Text = name;
            textBoxLocationDesc.Text = description;
        }

        public string EnteredName => textBoxLocationName.Text.Trim();

        public string EnteredDescription => textBoxLocationDesc.Text.Trim();

        private void btnSave_Click(object sender, EventArgs e)
        {
            if (EnteredName.Length == 0)
            {
                MessageBox.Show("A name is required.", "Validation Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DialogResult = DialogResult.OK;
        }
    }
}
