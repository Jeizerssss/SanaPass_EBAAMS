using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace SanaPass_EBAAMS.Helpers
{
    // The staff app's look: rounded surfaces, pill menu, status chips. Maroon stays the brand.
    public static class Modern
    {
        private static readonly Font Icons = new Font("Segoe MDL2 Assets", 12F);
        private static readonly Font Small = new Font("Segoe UI", 8.5F, FontStyle.Bold);

        public static GraphicsPath Rounded(Rectangle area, int radius)
        {
            int size = Math.Max(2, Math.Min(radius * 2, Math.Min(area.Width, area.Height)));
            var path = new GraphicsPath();
            path.AddArc(area.X, area.Y, size, size, 180, 90);
            path.AddArc(area.Right - size, area.Y, size, size, 270, 90);
            path.AddArc(area.Right - size, area.Bottom - size, size, size, 0, 90);
            path.AddArc(area.X, area.Bottom - size, size, size, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static void Fill(Graphics g, Rectangle area, int radius, Color color, Color? border = null)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var path = Rounded(area, radius))
            {
                using (var brush = new SolidBrush(color)) g.FillPath(brush, path);
                if (border.HasValue)
                {
                    using (var pen = new Pen(border.Value)) g.DrawPath(pen, path);
                }
            }
        }

        // "behind" is the color around the corners, when the parent is not a plain one.
        public static void Button(Button button, Color? behind = null)
        {
            bool hover = false;
            button.Cursor = Cursors.Hand;
            button.MouseEnter += (sender, e) => { hover = true; button.Invalidate(); };
            button.MouseLeave += (sender, e) => { hover = false; button.Invalidate(); };
            button.Paint += (sender, e) =>
            {
                bool primary = button.BackColor.ToArgb() == Theme.Maroon.ToArgb();
                Color back = !button.Enabled ? Theme.Line
                    : primary ? (hover ? Theme.Accent : Theme.Maroon)
                    : hover ? Theme.GoldTint : Color.White;
                Color text = !button.Enabled ? Theme.Muted : primary ? Color.White : Theme.Maroon;

                e.Graphics.Clear(behind ?? button.Parent?.BackColor ?? Theme.Cream);
                var area = new Rectangle(0, 0, button.Width - 1, button.Height - 1);
                Fill(e.Graphics, area, 10, back, primary || !button.Enabled ? (Color?)null : Theme.Line);
                TextRenderer.DrawText(e.Graphics, button.Text, Theme.Bold, area, text,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                    (button.UseMnemonic ? TextFormatFlags.Default : TextFormatFlags.NoPrefix));
                if (button.Focused) ControlPaint.DrawFocusRectangle(e.Graphics, Rectangle.Inflate(area, -4, -4));
            };
        }

        // Menu across the top: the current page is a white pill; the account shows initials.
        public static void TopMenu(string initials, Button account, params Button[] pages)
        {
            foreach (var button in pages.Concat(new[] { account }))
            {
                bool hover = false;
                bool tabbed = false;
                button.MouseEnter += (sender, e) => { hover = true; button.Invalidate(); };
                button.MouseLeave += (sender, e) => { hover = false; button.Invalidate(); };
                button.KeyUp += (sender, e) => { if (e.KeyCode == Keys.Tab) { tabbed = true; button.Invalidate(); } };
                button.Leave += (sender, e) => { tabbed = false; button.Invalidate(); };
                button.Paint += (sender, e) =>
                {
                    bool active = button.BackColor.ToArgb() == Theme.ActiveItem.ToArgb();
                    var g = e.Graphics;
                    g.Clear(Theme.Maroon);
                    var pill = new Rectangle(0, 1, button.Width - 1, button.Height - 3);

                    if (active) Fill(g, pill, 20, Color.White);
                    else if (hover) Fill(g, pill, 20, Theme.ActiveItem);

                    Color color = active ? Theme.Maroon : Color.FromArgb(244, 226, 226);
                    var label = pill;

                    if (button == account)
                    {
                        var circle = new Rectangle(6, (button.Height - 28) / 2, 28, 28);
                        Fill(g, circle, 14, Theme.Gold);
                        TextRenderer.DrawText(g, initials, Small, circle, Theme.Ink,
                            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                        label = new Rectangle(40, 0, button.Width - 44, button.Height);
                    }

                    TextRenderer.DrawText(g, button.Text, active ? Theme.Bold : Theme.Body, label, color,
                        TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis |
                        (button == account ? TextFormatFlags.Left : TextFormatFlags.HorizontalCenter));
                    if (tabbed && button.Focused) ControlPaint.DrawFocusRectangle(g, Rectangle.Inflate(pill, -5, -5));
                };
            }
        }

        // A rounded label with a tinted background, used for statuses.
        public static void Chip(Graphics g, Rectangle cell, string text, Color color)
        {
            if (string.IsNullOrEmpty(text)) return;
            int width = Math.Min(cell.Width - 12, TextRenderer.MeasureText(text, Small).Width + 18);
            var chip = new Rectangle(cell.X + 6, cell.Y + (cell.Height - 24) / 2, width, 24);
            Color tint = Color.FromArgb(
                255 - (255 - color.R) / 8, 255 - (255 - color.G) / 8, 255 - (255 - color.B) / 8);
            Fill(g, chip, 12, tint);
            TextRenderer.DrawText(g, text, Small, chip, color,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }

        // Applies the look to a screen already styled by Theme.Minimal.
        public static void Restyle(Control root)
        {
            if (root is Button button)
            {
                Button(button);
                return;
            }

            if (root is DataGridView grid)
            {
                Grid(grid);
                return;
            }

            foreach (Control child in root.Controls) Restyle(child);
        }

        private static void Grid(DataGridView grid)
        {
            grid.RowTemplate.Height = 46;
            grid.ColumnHeadersHeight = 44;
            grid.DefaultCellStyle.Padding = new Padding(8, 0, 0, 0);
            grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(8, 0, 0, 0);
            grid.ColumnHeadersDefaultCellStyle.Font = Small;

            grid.CellPainting += (sender, e) =>
            {
                if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
                string column = grid.Columns[e.ColumnIndex].Name;
                if (column != "rStatus" && column != "eStatus" && column != "fineStatus" &&
                    column != "mStatus") return;

                string status = e.FormattedValue as string;
                e.Paint(e.CellBounds, DataGridViewPaintParts.Background |
                    DataGridViewPaintParts.SelectionBackground | DataGridViewPaintParts.Border);
                Chip(e.Graphics, e.CellBounds, status, Theme.StatusColor(status));
                e.Handled = true;
            };
        }
    }
}
