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
    public partial class EditCategory : Form
    {
        public EditCategory()
        {
            InitializeComponent();
            Theme.Dialog(this, "CATEGORY DETAILS",
                new (string, Control)[] { ("Name", textBoxCategoryName), ("Description", textBoxCategoryDesc) },
                btnSave);
            btnSave.Click += btnSave_Click;
            AcceptButton = btnSave;
            StartPosition = FormStartPosition.CenterParent;
        }

        public EditCategory(string name, string description) : this()
        {
            textBoxCategoryName.Text = name;
            textBoxCategoryDesc.Text = description;
        }

        public string EnteredName => textBoxCategoryName.Text.Trim();

        public string EnteredDescription => textBoxCategoryDesc.Text.Trim();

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
