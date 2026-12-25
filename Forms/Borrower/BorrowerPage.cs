using SanaPass_EBAAMS.Helpers;
using System;
using System.Drawing;
using System.Windows.Forms;

namespace SanaPass_EBAAMS.Forms.Borrower
{
    // A scrolling column with a heading, shared by the borrower's screens.
    public class BorrowerPage : UserControl
    {
        private const int MaxWidth = 1040;
        protected readonly FlowLayoutPanel Column = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            BackColor = Theme.Cream
        };

        protected BorrowerPage()
        {
            AutoScaleMode = AutoScaleMode.None;
            BackColor = Theme.Cream;
            Font = Theme.Body;
            Controls.Add(Column);
            Column.Resize += (sender, e) => Arrange();
        }

        // Every row is as wide as the column, which stays centered on wide windows.
        protected void Arrange()
        {
            int space = Column.ClientSize.Width - SystemInformation.VerticalScrollBarWidth;
            int width = Math.Max(400, Math.Min(MaxWidth, space - 48));
            int side = Math.Max(24, (space - width) / 2);

            Column.SuspendLayout();
            Column.Padding = new Padding(side, 18, 0, 18);
            foreach (Control row in Column.Controls) row.Width = width;
            Column.ResumeLayout();
        }

        protected void Clear()
        {
            while (Column.Controls.Count > 0) Column.Controls[0].Dispose();
        }

        protected void Add(Control row, int spaceBelow = 14)
        {
            row.Margin = new Padding(0, 0, 0, spaceBelow);
            Column.Controls.Add(row);
        }

        protected static Label TextLabel(string text, float size, Color color, bool bold = false)
        {
            return new Label
            {
                Text = text,
                Font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular),
                ForeColor = color,
                BackColor = Color.Transparent,
                AutoEllipsis = true,
                UseMnemonic = false
            };
        }

        protected void Heading(string title, string subtitle)
        {
            var heading = TextLabel(title, 22F, Theme.Ink, true);
            heading.Height = 44;
            Add(heading, 0);
            var note = TextLabel(subtitle, 10.5F, Theme.Muted);
            note.Height = 26;
            Add(note, 18);
        }

        protected static Button Action(string text, bool primary, Color behind, int width = 130)
        {
            var button = new Button
            {
                Text = text,
                UseMnemonic = false,
                Size = new Size(width, 36),
                BackColor = primary ? Theme.Maroon : Color.White,
                FlatStyle = FlatStyle.Flat
            };
            button.FlatAppearance.BorderSize = 0;
            Modern.Button(button, behind);
            return button;
        }

        // A short message for when a list has nothing in it.
        protected void Empty(string message)
        {
            var card = new Card { Height = 90 };
            var label = TextLabel(message, 10.5F, Theme.Muted);
            label.Dock = DockStyle.Fill;
            label.TextAlign = ContentAlignment.MiddleCenter;
            card.Padding = new Padding(12);
            card.Controls.Add(label);
            Add(card);
        }

        protected static void ShowError(string what, Exception ex)
        {
            MessageBox.Show($"Unable to {what}: {ex.Message}", "SanaPass",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    // A white rounded surface.
    public class Card : Panel
    {
        public Card()
        {
            BackColor = Theme.Cream;
            DoubleBuffered = true;
            ResizeRedraw = true;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Modern.Fill(e.Graphics, new Rectangle(0, 0, Width - 1, Height - 1), 16, Color.White, Theme.Line);
            base.OnPaint(e);
        }
    }
}
