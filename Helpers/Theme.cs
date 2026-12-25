using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace SanaPass_EBAAMS.Helpers
{
    // One place for colors and layout. Screens keep their designer controls and event
    // handlers, and arrange them here so that they resize with the window.
    public static class Theme
    {
        public static readonly Color Maroon = Color.Maroon;
        public static readonly Color Accent = Color.FromArgb(180, 0, 0);
        public static readonly Color Surface = Color.FromArgb(245, 246, 248);

        public static readonly Font Body = new Font("Segoe UI", 10F);
        public static readonly Font Bold = new Font("Segoe UI", 10F, FontStyle.Bold);
        public static readonly Font Heading = new Font("Segoe UI", 18F, FontStyle.Bold);
        public static readonly Font Figure = new Font("Segoe UI", 30F, FontStyle.Bold);

        public static void Button(Button button, bool onDark = true)
        {
            button.Font = Body;
            button.Dock = DockStyle.None;
            button.Anchor = AnchorStyles.None;
            button.FlatStyle = FlatStyle.Flat;
            button.UseVisualStyleBackColor = false;
            button.BackColor = onDark ? Color.White : Maroon;
            button.ForeColor = onDark ? Maroon : Color.White;
            button.FlatAppearance.BorderSize = 0;
            button.Cursor = Cursors.Hand;
            button.AutoSize = false;
            button.Size = new Size(Math.Max(104, TextRenderer.MeasureText(button.Text, Body).Width + 30), 36);
            button.Margin = new Padding(4);
        }

        public static void Placeholder(TextBox box, string hint)
        {
            box.Text = hint;
            box.ForeColor = Color.Gray;
            box.Enter += (sender, e) =>
            {
                if (box.Text == hint) box.Text = string.Empty;
                box.ForeColor = Color.Black;
            };
            box.Leave += (sender, e) =>
            {
                if (box.Text.Length > 0) return;
                box.Text = hint;
                box.ForeColor = Color.Gray;
            };
        }

        public static void Grid(DataGridView grid)
        {
            grid.Dock = DockStyle.Fill;
            grid.BackgroundColor = Color.White;
            grid.BorderStyle = BorderStyle.None;
            grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            grid.GridColor = Color.Gainsboro;
            grid.RowHeadersVisible = false;
            grid.ReadOnly = true;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToResizeRows = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.EnableHeadersVisualStyles = false;
            grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            grid.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.False;
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            grid.ColumnHeadersHeight = 38;
            grid.ColumnHeadersDefaultCellStyle.BackColor = Surface;
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.Black;
            grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Surface;
            grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = Color.Black;
            grid.ColumnHeadersDefaultCellStyle.Font = Bold;
            grid.DefaultCellStyle.Font = Body;
            grid.DefaultCellStyle.ForeColor = Color.Black;
            grid.DefaultCellStyle.BackColor = Color.White;
            grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(250, 224, 224);
            grid.DefaultCellStyle.SelectionForeColor = Color.Black;
            grid.RowTemplate.Height = 32;
            grid.Paint += (sender, e) =>
            {
                if (grid.Rows.Count > 0) return;
                var area = new Rectangle(0, grid.ColumnHeadersHeight, grid.Width, 80);
                TextRenderer.DrawText(e.Graphics, "Nothing to show yet.", Body, area, Color.Gray,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            };
        }

        // Shows a readable name in a column that holds an ID.
        public static void ShowNames(DataGridView grid, string column, string header, IDictionary<int, string> names)
        {
            grid.Columns[column].HeaderText = header;
            grid.CellFormatting += (sender, e) =>
            {
                if (e.RowIndex < 0 || grid.Columns[e.ColumnIndex].Name != column) return;
                if (e.Value is int id && names.TryGetValue(id, out string name))
                {
                    e.Value = name;
                    e.FormattingApplied = true;
                }
            };
        }

        private static FlowLayoutPanel Row(IEnumerable<Control> controls)
        {
            var row = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                Anchor = AnchorStyles.Right,
                Margin = Padding.Empty
            };
            row.Controls.AddRange(controls.ToArray());
            return row;
        }

        // A maroon bar with something on the left and controls on the right.
        private static TableLayoutPanel Bar(DockStyle dock, int height, IEnumerable<Control> left, IEnumerable<Control> right)
        {
            var bar = new TableLayoutPanel
            {
                Dock = dock,
                Height = height,
                BackColor = Maroon,
                ColumnCount = 2,
                RowCount = 1,
                Padding = new Padding(16, 0, 12, 0)
            };
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            bar.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            var leftRow = Row(left);
            leftRow.Anchor = AnchorStyles.Left;
            bar.Controls.Add(leftRow, 0, 0);
            bar.Controls.Add(Row(right), 1, 0);
            return bar;
        }

        private static Label Title(string text)
        {
            return new Label { Text = text, Font = Heading, ForeColor = Color.White, AutoSize = true };
        }

        private static void Info(Control label)
        {
            label.Font = Body;
            label.ForeColor = Color.White;
            if (label is Label) label.BackColor = Color.Transparent;
            label.AutoSize = true;
            label.Dock = DockStyle.None;
            label.Anchor = AnchorStyles.Left;
            label.Margin = new Padding(0, 4, 4, 4);
        }

        private static void Filter(Control control)
        {
            control.Font = Body;
            control.Dock = DockStyle.None;
            control.Anchor = AnchorStyles.None;
            control.Margin = new Padding(4);

            if (control is Button button)
            {
                Button(button);
            }
            else if (control is ComboBox combo)
            {
                combo.DropDownStyle = ComboBoxStyle.DropDownList;
                combo.ForeColor = Color.Black;
                combo.Width = 170;
            }
            else
            {
                control.Width = 220;
            }
        }

        // Title and filters on top, table in the middle, summary and actions at the bottom.
        public static void ListPage(
            UserControl page,
            string title,
            Control[] filters,
            DataGridView grid,
            Control[] summary,
            Button[] actions)
        {
            page.SuspendLayout();
            page.AutoScaleMode = AutoScaleMode.None;
            page.Controls.Clear();
            page.BackColor = Color.White;
            page.Padding = Padding.Empty;

            foreach (var control in filters) Filter(control);
            foreach (var label in summary) Info(label);
            foreach (var button in actions) Button(button);
            Grid(grid);

            page.Controls.Add(grid);
            page.Controls.Add(Bar(DockStyle.Bottom, 64, summary, actions));
            page.Controls.Add(Bar(DockStyle.Top, 76, new Control[] { Title(title) }, filters));
            grid.BringToFront();
            page.ResumeLayout(true);
        }

        public static Panel Card(string caption, Label figure, string footnote = null)
        {
            var card = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Maroon,
                Margin = new Padding(8),
                Padding = new Padding(8)
            };

            figure.AutoSize = false;
            figure.Dock = DockStyle.Fill;
            figure.Font = Figure;
            figure.ForeColor = Color.White;
            figure.BackColor = Color.Transparent;
            figure.TextAlign = ContentAlignment.MiddleCenter;
            card.Controls.Add(figure);
            card.Controls.Add(CardText(caption, DockStyle.Top));

            if (footnote != null) card.Controls.Add(CardText(footnote, DockStyle.Bottom));
            figure.BringToFront();
            return card;
        }

        private static Label CardText(string text, DockStyle dock)
        {
            return new Label
            {
                Text = text,
                Dock = dock,
                Height = 24,
                Font = Bold,
                ForeColor = Color.White,
                TextAlign = ContentAlignment.MiddleCenter
            };
        }

        public static TableLayoutPanel CardRow(int height, params Panel[] cards)
        {
            var row = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = height,
                ColumnCount = cards.Length,
                RowCount = 1,
                BackColor = Color.White,
                Padding = new Padding(8)
            };
            row.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            for (int i = 0; i < cards.Length; i++)
            {
                row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F / cards.Length));
                row.Controls.Add(cards[i], i, 0);
            }

            return row;
        }

        public static TableLayoutPanel Header(string title, Control subtitle, params Control[] right)
        {
            var left = new List<Control> { Title(title) };

            if (subtitle != null)
            {
                Info(subtitle);
                subtitle.Margin = new Padding(12, 14, 0, 0);
                left.Add(subtitle);
            }

            foreach (var control in right)
            {
                if (control is Button button) Button(button);
                else Info(control);
            }

            return Bar(DockStyle.Top, 76, left, right);
        }

        public static string DayName(DateTime day)
        {
            if (day.Date == DateTime.Today) return "Today";
            if (day.Date == DateTime.Today.AddDays(-1)) return "Yesterday";
            return day.ToString("dddd, MMMM d, yyyy");
        }

        // Draws rows that name a day as one wide band. "heading" returns null for ordinary rows.
        public static void DayBands(DataGridView grid, Func<object, string> heading)
        {
            grid.CellPainting += (sender, e) =>
            {
                if (e.RowIndex < 0 || heading(grid.Rows[e.RowIndex].DataBoundItem) == null) return;
                e.Paint(e.CellBounds, DataGridViewPaintParts.Background |
                    DataGridViewPaintParts.SelectionBackground);
                e.Handled = true;
            };
            grid.RowPostPaint += (sender, e) =>
            {
                string text = heading(grid.Rows[e.RowIndex].DataBoundItem);
                if (text == null) return;
                var area = new Rectangle(e.RowBounds.X + 10, e.RowBounds.Y,
                    e.RowBounds.Width - 10, e.RowBounds.Height);
                TextRenderer.DrawText(e.Graphics, text, Bold, area, Maroon,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
            };
            grid.DataBindingComplete += (sender, e) =>
            {
                foreach (DataGridViewRow row in grid.Rows)
                {
                    if (heading(row.DataBoundItem) == null) continue;
                    row.DefaultCellStyle.BackColor = GoldTint;
                    row.DefaultCellStyle.SelectionBackColor = GoldTint;
                }
            };
        }

        // Keeps a screen's content away from the window edges and the sidebar.
        public static void Breathe(Control page)
        {
            page.Padding = new Padding(24, 12, 24, 16);
            PadCells(page);
        }

        private static void PadCells(Control root)
        {
            if (root is DataGridView grid)
            {
                grid.DefaultCellStyle.Padding = new Padding(10, 0, 0, 0);
                grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(10, 0, 0, 0);
            }

            foreach (Control child in root.Controls) PadCells(child);
        }

        // Sidebar on the left, the current view filling the rest of a resizable window.
        public static void Shell(
            Form form,
            Panel sidebar,
            Panel content,
            PictureBox logo,
            Label systemName,
            Button[] navigation,
            Button[] account)
        {
            form.SuspendLayout();
            form.FormBorderStyle = FormBorderStyle.Sizable;
            form.MaximizeBox = true;
            form.MinimizeBox = true;
            form.ForeColor = Color.Black;
            form.ClientSize = new Size(1200, 680);
            form.MinimumSize = new Size(1100, 640);
            form.StartPosition = FormStartPosition.CenterScreen;

            sidebar.Dock = DockStyle.Left;
            sidebar.Width = 230;
            sidebar.BackColor = Maroon;
            content.Dock = DockStyle.Fill;
            content.BringToFront();

            logo.SetBounds(16, 20, 56, 56);
            logo.SizeMode = PictureBoxSizeMode.Zoom;
            systemName.AutoSize = true;
            systemName.Location = new Point(80, 32);

            for (int i = 0; i < navigation.Length; i++)
            {
                NavigationButton(navigation[i], 104 + i * 50, AnchorStyles.Top);
            }

            for (int i = 0; i < account.Length; i++)
            {
                NavigationButton(account[i], sidebar.Height - (account.Length - i) * 48 - 12, AnchorStyles.Bottom);
            }

            form.ResumeLayout(true);
        }

        private static void NavigationButton(Button button, int top, AnchorStyles edge)
        {
            button.Dock = DockStyle.None;
            button.SetBounds(12, top, 206, 44);
            button.Anchor = edge | AnchorStyles.Left;
            button.ForeColor = Color.White;
            button.Font = Body;
            button.TextAlign = ContentAlignment.MiddleLeft;
            button.Padding = new Padding(12, 0, 0, 0);
        }

        // The look shared by admin, staff and borrower: maroon as the brand color,
        // a warm off-white page, and gold from the school seal as a small accent.
        public static readonly Color Gold = Color.FromArgb(222, 170, 46);
        public static readonly Color GoldTint = Color.FromArgb(253, 243, 217);
        public static readonly Color Cream = Color.FromArgb(251, 248, 244);
        public static readonly Color Ink = Color.FromArgb(38, 30, 32);
        public static readonly Color Muted = Color.FromArgb(125, 112, 114);
        public static readonly Color Line = Color.FromArgb(235, 228, 222);

        // Restyles a screen that was already laid out by the methods above.
        public static void Minimal(Control root)
        {
            if (root is DataGridView grid)
            {
                MinimalGrid(grid);
                return;
            }

            if (root is Button button)
            {
                bool primary = button.BackColor.ToArgb() == Maroon.ToArgb();
                button.BackColor = primary ? Maroon : Color.White;
                button.ForeColor = primary ? Color.White : Maroon;
                button.FlatAppearance.BorderSize = primary ? 0 : 1;
                button.FlatAppearance.BorderColor = Line;

                Color enabledColor = button.BackColor;
                button.EnabledChanged += (sender, e) => button.BackColor = button.Enabled ? enabledColor : Line;
                if (!button.Enabled) button.BackColor = Line;
                return;
            }

            if (root is Label label)
            {
                // Card captions are bold and small; titles and figures are large.
                bool caption = label.Parent is Panel && label.Font.Bold && label.Font.Size < 12;
                label.ForeColor = label.Font.Size >= 16 ? Maroon : caption ? Muted : Ink;
                return;
            }

            if (root is UserControl)
            {
                root.BackColor = Cream;
            }
            else if (root is TableLayoutPanel)
            {
                root.BackColor = Cream;
            }
            else if (root is Panel && root.BackColor.ToArgb() == Maroon.ToArgb())
            {
                // A dashboard card: white with a gold edge along the top.
                root.BackColor = Color.White;
                root.Paint += (sender, e) =>
                {
                    ControlPaint.DrawBorder(e.Graphics, root.ClientRectangle, Line, ButtonBorderStyle.Solid);
                    using (var gold = new SolidBrush(Gold))
                    {
                        e.Graphics.FillRectangle(gold, 0, 0, root.Width, 4);
                    }
                };
                root.Resize += (sender, e) => root.Invalidate();
            }

            foreach (Control child in root.Controls) Minimal(child);
        }

        private static void MinimalGrid(DataGridView grid)
        {
            grid.GridColor = Line;
            grid.ColumnHeadersDefaultCellStyle.BackColor = Color.White;
            grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Color.White;
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Muted;
            grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = Muted;
            grid.DefaultCellStyle.ForeColor = Ink;
            grid.DefaultCellStyle.SelectionForeColor = Ink;
            grid.DefaultCellStyle.SelectionBackColor = GoldTint;
            grid.RowTemplate.Height = 36;

            grid.CellFormatting += (sender, e) =>
            {
                if (e.RowIndex < 0) return;
                string column = grid.Columns[e.ColumnIndex].Name;
                if (column != "rStatus" && column != "eStatus" && column != "fineStatus" &&
                    column != "uStatus" && column != "mStatus") return;

                Color color = StatusColor(e.Value as string);
                e.CellStyle.ForeColor = color;
                e.CellStyle.SelectionForeColor = color;
                e.CellStyle.Font = Bold;
            };
        }

        internal static Color StatusColor(string status)
        {
            switch (status)
            {
                case "Available":
                case "Returned":
                case "Paid":
                case "Active":
                case "Completed":
                    return Color.FromArgb(36, 122, 77);
                case "Pending":
                case "Pending Approval":
                case "Pending Release":
                case "Partial":
                case "Under Maintenance":
                case "In Progress":
                    return Color.FromArgb(166, 112, 0);
                case "Issued":
                case "Pending Return":
                case "Unpaid":
                    return Maroon;
                default:
                    return Muted;
            }
        }

        internal static readonly Color ActiveItem = Color.FromArgb(153, 26, 26);
        private static readonly Color IdleText = Color.FromArgb(236, 214, 214);

        public static void Sidebar(Panel sidebar, Label systemName, params Button[] buttons)
        {
            sidebar.BackColor = Maroon;
            systemName.ForeColor = Color.White;

            foreach (var button in buttons)
            {
                button.BackColor = Maroon;
                button.ForeColor = IdleText;
                button.Font = Body;
                button.Cursor = Cursors.Hand;
                button.FlatStyle = FlatStyle.Flat;
                button.FlatAppearance.BorderSize = 0;
                button.FlatAppearance.BorderColor = Maroon;
                button.FlatAppearance.MouseOverBackColor = ActiveItem;
                button.FlatAppearance.MouseDownBackColor = ActiveItem;

                // A gold marker beside the current page.
                button.Paint += (sender, e) =>
                {
                    var item = (Button)sender;
                    if (item.BackColor.ToArgb() != ActiveItem.ToArgb()) return;
                    using (var gold = new SolidBrush(Gold))
                    {
                        e.Graphics.FillRectangle(gold, 0, 0, 4, item.Height);
                    }
                };
            }
        }

        private static readonly Font Icons = new Font("Segoe MDL2 Assets", 12F);

        // An icon before each menu label, so pages can be found at a glance.
        public static void SidebarIcons(params (Button Button, string Glyph)[] items)
        {
            foreach (var (button, glyph) in items)
            {
                button.Padding = new Padding(44, 0, 0, 0);
                button.Paint += (sender, e) => TextRenderer.DrawText(e.Graphics, glyph, Icons,
                    new Rectangle(14, 0, 28, ((Button)sender).Height), ((Button)sender).ForeColor,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter);
            }
        }

        // The current page is marked by shade, the gold bar and bold text, not color alone.
        public static void Highlight(IEnumerable<Button> buttons, Button activeButton)
        {
            foreach (var button in buttons)
            {
                bool active = button == activeButton;
                button.BackColor = active ? ActiveItem : Maroon;
                button.ForeColor = active ? Color.White : IdleText;
                button.Font = active ? Bold : Body;
                button.Invalidate();
            }
        }

        public static bool ConfirmLogout(IWin32Window owner)
        {
            return MessageBox.Show(owner, "Do you want to log out?", "Log Out",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
        }

        // A dialog with a heading, labelled fields and right-aligned buttons.
        public static void Dialog(Form form, string title, (string Label, Control Field)[] fields, params Button[] buttons)
        {
            const int width = 480;

            form.SuspendLayout();
            form.AutoScaleMode = AutoScaleMode.None;
            form.Controls.Clear();
            form.Font = Body;
            form.BackColor = Color.White;
            form.ForeColor = Color.Black;
            form.FormBorderStyle = FormBorderStyle.FixedDialog;
            form.MaximizeBox = false;
            form.MinimizeBox = false;
            form.StartPosition = FormStartPosition.CenterParent;

            form.Controls.Add(new Label
            {
                Text = title,
                Font = Heading,
                BackColor = Maroon,
                ForeColor = Color.White,
                TextAlign = ContentAlignment.MiddleCenter,
                Bounds = new Rectangle(0, 0, width, 64)
            });

            int top = 82;
            int tab = 0;

            foreach (var (text, field) in fields)
            {
                form.Controls.Add(new Label { Text = text, Bounds = new Rectangle(20, top + 3, 150, 24) });

                bool tall = field is TextBox box && box.Multiline;
                field.Dock = DockStyle.None;
                field.Anchor = AnchorStyles.Top | AnchorStyles.Left;
                field.Font = Body;
                field.ForeColor = Color.Black;
                field.BackColor = Color.White;
                field.TabIndex = tab++;

                if (field is Label value)
                {
                    value.AutoSize = false;
                    value.AutoEllipsis = true;
                    value.UseMnemonic = false;
                    value.TextAlign = ContentAlignment.TopLeft;
                    value.Bounds = new Rectangle(175, top + 3, 285, 24);
                }
                else
                {
                    field.Bounds = new Rectangle(175, top, 285, tall ? 72 : 27);
                }

                form.Controls.Add(field);
                top += (tall ? 72 : 27) + 10;
            }

            int right = width - 20;

            foreach (var button in buttons.Reverse())
            {
                Button(button, false);
                button.Location = new Point(right - button.Width, top + 10);
                button.TabIndex = tab + Array.IndexOf(buttons, button);
                right -= button.Width + 8;
                form.Controls.Add(button);
            }

            form.ClientSize = new Size(width, top + 62);
            form.ResumeLayout(false);
        }
    }
}
