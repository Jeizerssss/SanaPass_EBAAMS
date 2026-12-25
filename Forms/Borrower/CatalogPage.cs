using SanaPass_EBAAMS.DataRepo;
using SanaPass_EBAAMS.Helpers;
using SanaPass_EBAAMS.Interfaces;
using SanaPass_EBAAMS.Models;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace SanaPass_EBAAMS.Forms.Borrower
{
    // Available equipment as cards, narrowed by search or category.
    public class CatalogPage : BorrowerPage
    {
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr handle, int message, IntPtr wParam, string lParam);

        private readonly User _user;
        private readonly IEquipmentService _equipment;
        private readonly IRequestService _requests;
        private readonly TextBox _search = new TextBox { BorderStyle = BorderStyle.None };
        private readonly FlowLayoutPanel _categories = new FlowLayoutPanel { Height = 44, WrapContents = false, AutoScroll = false };
        private readonly FlowLayoutPanel _grid = new FlowLayoutPanel { AutoSize = false };
        private Dictionary<int, string> _categoryNames = new Dictionary<int, string>();
        private Dictionary<int, string> _locationNames = new Dictionary<int, string>();
        private int _category;

        public CatalogPage(User user, IEquipmentService equipment, IRequestService requests)
        {
            _user = user;
            _equipment = equipment;
            _requests = requests;

            Heading("Browse equipment", "Pick an item and tell us when you need it.");

            var box = new Card { Height = 46 };
            var glass = TextLabel("\uE721", 11F, Theme.Muted);
            glass.Font = new Font("Segoe MDL2 Assets", 11F);
            glass.SetBounds(16, 15, 22, 20);
            _search.Font = new Font("Segoe UI", 11F);
            _search.AccessibleName = "Search equipment";
            box.Controls.Add(glass);
            box.Controls.Add(_search);
            box.Resize += (sender, e) => _search.SetBounds(48, 12, box.Width - 66, 24);
            // The Windows hint text for an empty box, kept while it has focus (the 1).
            _search.HandleCreated += (sender, e) =>
                SendMessage(_search.Handle, 0x1501, (IntPtr)1, "Search by name");
            _search.TextChanged += (sender, e) => Render();
            Add(box, 10);
            Add(_categories, 10);
            Add(_grid);
            _grid.Resize += (sender, e) => SizeCards();

            try
            {
                var factory = new MySqlConnectionFactory();
                _categoryNames = new CategoryRepository(factory).getAll()
                    .ToDictionary(c => c.categoryID, c => c.cName);
                _locationNames = new LocationRepository(factory).getAll()
                    .ToDictionary(l => l.locationID, l => l.lName);
                AddCategory(0, "All");
                foreach (var category in _categoryNames) AddCategory(category.Key, category.Value);
                Render();
            }
            catch (Exception ex)
            {
                ShowError("load the equipment list", ex);
            }
        }

        private void AddCategory(int id, string name)
        {
            var chip = Action(name, id == _category, Theme.Cream,
                TextRenderer.MeasureText(name, Theme.Bold).Width + 30);
            chip.Tag = id;
            chip.Margin = new Padding(0, 0, 8, 0);
            chip.Click += (sender, e) =>
            {
                _category = id;
                foreach (Button other in _categories.Controls)
                {
                    other.BackColor = (int)other.Tag == _category ? Theme.Maroon : Color.White;
                    other.Invalidate();
                }
                Render();
            };
            _categories.Controls.Add(chip);
        }

        private void Render()
        {
            try
            {
                string search = _search.Text.Trim();
                var waiting = new HashSet<int>(_requests.getRequestsByUserId(_user.userID)
                    .Where(r => r.rStatus == "Pending" || r.rStatus == "Pending Approval" ||
                        r.rStatus == "Pending Release")
                    .Select(r => r.equipmentID));
                var items = _equipment.getAllEquipment()
                    .Where(item => item.eStatus == "Available" &&
                        (_category == 0 || item.categoryID == _category) &&
                        item.eName.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0)
                    .OrderBy(item => item.eName)
                    .ToList();

                _grid.SuspendLayout();
                while (_grid.Controls.Count > 0) _grid.Controls[0].Dispose();

                foreach (var item in items)
                {
                    _grid.Controls.Add(ItemCard(item, waiting.Contains(item.equipmentID)));
                }

                if (items.Count == 0)
                {
                    var none = TextLabel("No available items match. Try another word or category.", 10.5F, Theme.Muted);
                    none.Size = new Size(460, 30);
                    _grid.Controls.Add(none);
                }

                _grid.ResumeLayout();
                SizeCards();
            }
            catch (Exception ex)
            {
                ShowError("load the equipment list", ex);
            }
        }

        // As many columns as fit, filling the row.
        private void SizeCards()
        {
            var cards = _grid.Controls.OfType<Card>().ToList();
            if (cards.Count == 0)
            {
                _grid.Height = 40;
                return;
            }

            int columns = Math.Max(1, (_grid.Width + 14) / 294);
            int width = (_grid.Width - 14 * (columns - 1)) / columns - 1;

            for (int i = 0; i < cards.Count; i++)
            {
                cards[i].Width = width;
                cards[i].Margin = new Padding(0, 0, (i + 1) % columns == 0 ? 0 : 14, 14);
            }

            _grid.Height = (cards.Count + columns - 1) / columns * (cards[0].Height + 14);
        }

        private Card ItemCard(Equipment item, bool requested)
        {
            var card = new Card { Height = 186 };
            var category = TextLabel(_categoryNames.TryGetValue(item.categoryID, out string c) ? c.ToUpper() : "",
                8.5F, Theme.Muted, true);
            var name = TextLabel(item.eName, 12F, Theme.Ink, true);
            var about = TextLabel(item.eDesc, 9.5F, Theme.Muted);
            var place = TextLabel(_locationNames.TryGetValue(item.locationID, out string l) ? l : "", 9F, Theme.Muted);
            var borrow = Action(requested ? "Requested" : "Borrow", true, Color.White, 108);
            borrow.Enabled = !requested;
            borrow.AccessibleName = $"Borrow {item.eName}";
            borrow.Click += (sender, e) => Borrow(item);

            card.Controls.AddRange(new Control[] { category, name, about, place, borrow });
            card.Resize += (sender, e) =>
            {
                category.SetBounds(18, 16, card.Width - 36, 18);
                name.SetBounds(16, 38, card.Width - 32, 26);
                about.SetBounds(17, 68, card.Width - 34, 40);
                place.SetBounds(17, 148, card.Width - 142, 20);
                borrow.Location = new Point(card.Width - 124, 136);
            };
            return card;
        }

        private void Borrow(Equipment item)
        {
            using (var dialog = new Form { Text = "Borrow" })
            {
                var date = new DateTimePicker { MinDate = DateTime.Today, Format = DateTimePickerFormat.Long };
                var purpose = new TextBox { Multiline = true, MaxLength = 200 };
                var send = new Button { Text = "Send request", Width = 140 };
                var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel };

                Theme.Dialog(dialog, item.eName,
                    new (string, Control)[] { ("Borrow date", date), ("What is it for?", purpose) },
                    cancel, send);
                dialog.CancelButton = cancel;

                // The dialog stays open until the purpose is filled in and the request is saved.
                send.Click += (sender, e) =>
                {
                    if (string.IsNullOrWhiteSpace(purpose.Text))
                    {
                        MessageBox.Show("Tell us what you need it for.", "One more thing",
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
                        purpose.Focus();
                        return;
                    }

                    try
                    {
                        if (_requests.createRequest(new Request
                        {
                            userID = _user.userID,
                            equipmentID = item.equipmentID,
                            rLocation = item.locationID.ToString(),
                            rDesc = purpose.Text.Trim(),
                            rDate = date.Value.Date
                        }))
                        {
                            dialog.DialogResult = DialogResult.OK;
                        }
                        else
                        {
                            MessageBox.Show("The request could not be saved.", "SanaPass",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }
                    }
                    catch (Exception ex)
                    {
                        ShowError("send the request", ex);
                    }
                };

                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    MessageBox.Show("Request sent. You can follow it under My requests.", "All set",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    Render();
                }
            }
        }
    }
}
