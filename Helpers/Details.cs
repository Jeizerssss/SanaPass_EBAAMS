using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace SanaPass_EBAAMS.Helpers
{
    // The one look for every "Details" window: a heading, then quiet label and value rows.
    public static class Details
    {
        private const int Width = 480;
        private static readonly Font Kind = new Font("Segoe UI", 8.5F, FontStyle.Bold);
        private static readonly Font Title = new Font("Segoe UI", 17F, FontStyle.Bold);

        // A read-only window for plain values. "actions" sit beside the Close button.
        public static Form Create(string kind, string title, string status,
            (string Label, string Value)[] rows, params Button[] actions)
        {
            var form = new Form { Text = "Details" };
            var close = new Button { Text = "Close", DialogResult = DialogResult.Cancel };

            Layout(form, kind, () => title, () => status,
                rows.Select(row => (row.Label, (Control)new Label { Text = row.Value })).ToArray(),
                new[] { close }.Concat(actions).ToArray());
            form.CancelButton = close;
            return form;
        }

        // Lays out an existing form. The last button is the main one.
        // Title and status are read each time they are drawn, so edits show at once.
        public static void Layout(Form form, string kind, Func<string> title, Func<string> status,
            (string Label, Control Value)[] fields, params Button[] buttons)
        {
            form.SuspendLayout();
            form.AutoScaleMode = AutoScaleMode.None;
            form.Controls.Clear();
            form.Font = Theme.Body;
            form.BackColor = Color.White;
            form.FormBorderStyle = FormBorderStyle.FixedDialog;
            form.MaximizeBox = false;
            form.MinimizeBox = false;
            form.ShowIcon = false;
            form.StartPosition = FormStartPosition.CenterParent;

            var header = new Panel { Bounds = new Rectangle(0, 0, Width, 96), BackColor = Color.White };
            header.Paint += (sender, e) =>
            {
                var g = e.Graphics;
                using (var maroon = new SolidBrush(Theme.Maroon)) g.FillRectangle(maroon, 0, 0, Width, 5);

                string state = status?.Invoke();
                int chip = string.IsNullOrEmpty(state) ? 0 : TextRenderer.MeasureText(state, Theme.Bold).Width + 24;
                if (chip > 0)
                {
                    Modern.Chip(g, new Rectangle(Width - chip - 34, 40, chip + 12, 32), state,
                        Theme.StatusColor(state));
                }

                TextRenderer.DrawText(g, kind.ToUpper(), Kind, new Point(26, 24), Theme.Muted);
                TextRenderer.DrawText(g, title(), Title, new Rectangle(23, 44, Width - 60 - chip, 34), Theme.Ink,
                    TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            };
            form.Controls.Add(header);

            int top = 100;
            foreach (var (text, value) in fields)
            {
                form.Controls.Add(new Panel { Bounds = new Rectangle(28, top, Width - 56, 1), BackColor = Theme.Line });

                // Long text such as a purpose wraps onto more lines.
                int height = Math.Max(22, TextRenderer.MeasureText(value.Text ?? "", Theme.Body,
                    new Size(270, 0), TextFormatFlags.WordBreak).Height + 2);
                height = Math.Min(height, 110);

                form.Controls.Add(new Label
                {
                    Text = text,
                    ForeColor = Theme.Muted,
                    Bounds = new Rectangle(26, top + 11, 140, 22)
                });

                var label = (Label)value;
                label.AutoSize = false;
                label.AutoEllipsis = true;
                label.UseMnemonic = false;
                label.Dock = DockStyle.None;
                label.Anchor = AnchorStyles.Top | AnchorStyles.Left;
                label.Font = Theme.Body;
                label.ForeColor = Theme.Ink;
                label.BackColor = Color.White;
                label.TextAlign = ContentAlignment.TopLeft;
                label.Bounds = new Rectangle(176, top + 11, 278, height);
                label.TextChanged += (sender, e) => header.Invalidate();
                form.Controls.Add(label);
                top += height + 21;
            }

            var footer = new Panel { Bounds = new Rectangle(0, top + 4, Width, 72), BackColor = Theme.Cream };
            int right = Width - 24;

            foreach (var button in buttons.Reverse())
            {
                button.Size = new Size(Math.Max(100, TextRenderer.MeasureText(button.Text, Theme.Bold).Width + 36), 40);
                button.Location = new Point(right - button.Width, 16);
                button.BackColor = button == buttons.Last() ? Theme.Maroon : Color.White;
                button.FlatStyle = FlatStyle.Flat;
                button.FlatAppearance.BorderSize = 0;
                button.Anchor = AnchorStyles.Top | AnchorStyles.Left;
                button.Dock = DockStyle.None;
                Modern.Button(button, Theme.Cream);
                right -= button.Width + 8;
                footer.Controls.Add(button);
            }

            for (int i = 0; i < buttons.Length; i++) buttons[i].TabIndex = i;

            form.Controls.Add(footer);
            form.ClientSize = new Size(Width, footer.Bottom);
            form.ResumeLayout(false);
        }
    }
}
