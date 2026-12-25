using SanaPass_EBAAMS.Helpers;
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace SanaPass_EBAAMS.Forms
{
    // The staff landing page: a greeting banner, four tiles and today's work.
    public class StaffHome : UserControl
    {
        private readonly Hero _hero;
        private readonly Tile _approve = new Tile("\uE73E", "To approve", Color.FromArgb(166, 112, 0));
        private readonly Tile _release = new Tile("\uE7B8", "Ready to release", Color.FromArgb(36, 122, 77));
        private readonly Tile _loan = new Tile("\uE823", "Out on loan", Color.Maroon);
        private readonly Tile _fines = new Tile("\uE8C7", "Fines to collect", Color.FromArgb(150, 80, 20));
        private readonly DataGridView _tasks = new DataGridView();

        // Carries the request status to show.
        public event Action<string> RequestsRequested;
        public event Action FinesRequested;

        public StaffHome(string firstName)
        {
            AutoScaleMode = AutoScaleMode.None;
            BackColor = Theme.Cream;
            Padding = new Padding(20, 20, 20, 20);

            _hero = new Hero(firstName) { Dock = DockStyle.Top, Height = 128 };
            var refresh = new Button { Text = "Refresh", Size = new Size(110, 38), BackColor = Color.White };
            Modern.Button(refresh, Color.FromArgb(160, 28, 28));
            refresh.Click += (sender, e) => LoadData();
            _hero.Controls.Add(refresh);
            _hero.Resize += (sender, e) => refresh.Location = new Point(_hero.Width - 134, 45);

            var tiles = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 148,
                ColumnCount = 4,
                RowCount = 1,
                Padding = new Padding(0, 14, 0, 6),
                BackColor = Theme.Cream
            };
            tiles.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            var all = new[] { _approve, _release, _loan, _fines };
            for (int i = 0; i < all.Length; i++)
            {
                tiles.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
                all[i].Margin = new Padding(i == 0 ? 0 : 7, 0, i == 3 ? 0 : 7, 0);
                tiles.Controls.Add(all[i], i, 0);
            }

            _approve.Click += (sender, e) => RequestsRequested?.Invoke("Pending Approval");
            _release.Click += (sender, e) => RequestsRequested?.Invoke("Pending Release");
            _loan.Click += (sender, e) => RequestsRequested?.Invoke("Pending Return");
            _fines.Click += (sender, e) => FinesRequested?.Invoke();

            var list = new Surface { Dock = DockStyle.Fill, Padding = new Padding(10, 6, 10, 10) };
            var caption = new Label
            {
                Text = "Today's work",
                Dock = DockStyle.Top,
                Height = 40,
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = Theme.Ink,
                BackColor = Color.White,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(8, 0, 0, 0)
            };
            SetupGrid();
            list.Controls.Add(_tasks);
            list.Controls.Add(caption);
            _tasks.BringToFront();

            Controls.Add(list);
            Controls.Add(tiles);
            Controls.Add(_hero);
            list.BringToFront();

            LoadData();
        }

        private void SetupGrid()
        {
            Theme.Grid(_tasks);
            _tasks.AutoGenerateColumns = false;
            _tasks.MultiSelect = false;
            _tasks.ColumnHeadersVisible = false;
            _tasks.GridColor = Theme.Line;
            _tasks.RowTemplate.Height = 58;
            _tasks.DefaultCellStyle.SelectionBackColor = Theme.GoldTint;
            _tasks.DefaultCellStyle.SelectionForeColor = Theme.Ink;

            foreach (var (property, weight) in new[]
            {
                ("Borrower", 150), ("Item", 140), ("Detail", 80), ("Action", 110)
            })
            {
                _tasks.Columns.Add(new DataGridViewTextBoxColumn
                {
                    Name = property,
                    DataPropertyName = property,
                    FillWeight = weight
                });
            }

            _tasks.CellPainting += PaintCell;
            _tasks.CellDoubleClick += (sender, e) =>
            {
                if (e.RowIndex >= 0 && _tasks.Rows[e.RowIndex].DataBoundItem is TaskRow row)
                {
                    RequestsRequested?.Invoke(row.Status);
                }
            };
        }

        // Borrowers get an initials circle; the action is a chip that says what to do.
        private void PaintCell(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0 || !(_tasks.Rows[e.RowIndex].DataBoundItem is TaskRow row)) return;
            string column = _tasks.Columns[e.ColumnIndex].Name;
            if (column != "Borrower" && column != "Action") return;

            e.Paint(e.CellBounds, DataGridViewPaintParts.Background |
                DataGridViewPaintParts.SelectionBackground | DataGridViewPaintParts.Border);
            e.Handled = true;

            if (column == "Action")
            {
                Color color = row.Overdue ? Theme.Accent : Theme.StatusColor(row.Status);
                Modern.Chip(e.Graphics, e.CellBounds, row.Action, color);
                return;
            }

            var circle = new Rectangle(e.CellBounds.X + 8, e.CellBounds.Y + (e.CellBounds.Height - 36) / 2, 36, 36);
            Modern.Fill(e.Graphics, circle, 18, Theme.GoldTint);
            string initials = string.Concat(row.Borrower.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)
                .Take(2).Select(part => part.Substring(0, 1).ToUpper()));
            TextRenderer.DrawText(e.Graphics, initials, Theme.Bold, circle, Theme.Maroon,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            var name = new Rectangle(circle.Right + 10, e.CellBounds.Y,
                e.CellBounds.Right - circle.Right - 12, e.CellBounds.Height);
            TextRenderer.DrawText(e.Graphics, row.Borrower, Theme.Bold, name, Theme.Ink,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
        }

        private void LoadData()
        {
            try
            {
                var work = Workload.Load();
                _approve.Show(work.ToApprove.ToString(), "requests waiting");
                _release.Show(work.ToRelease.ToString(), "approved items");
                _loan.Show(work.OnLoan.ToString(),
                    work.Overdue > 0 ? $"{work.Overdue} overdue" : "none overdue", work.Overdue > 0);
                _fines.Show(work.UnpaidFines.ToString(),
                    work.Owed > 0 ? $"PHP {work.Owed:N2} owed" : "all settled");
                _tasks.DataSource = work.Rows;
                _hero.Summary = work.Rows.Count == 0
                    ? "You're all caught up."
                    : $"{work.ToApprove + work.ToRelease} to process  ·  {work.OnLoan} on loan  ·  {work.Overdue} overdue";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Unable to load your tasks: {ex.Message}", "Home",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // A white rounded card that holds other controls.
        private class Surface : Panel
        {
            public Surface()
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

        // The greeting banner.
        private class Hero : Panel
        {
            private static readonly Font Title = new Font("Segoe UI", 20F, FontStyle.Bold);
            private readonly string _title;
            private string _summary = "";

            public Hero(string firstName)
            {
                int hour = DateTime.Now.Hour;
                string greeting = hour < 12 ? "Good morning" : hour < 18 ? "Good afternoon" : "Good evening";
                _title = $"{greeting}, {firstName}";
                BackColor = Theme.Cream;
                DoubleBuffered = true;
                ResizeRedraw = true;
            }

            public string Summary
            {
                set { _summary = value; Invalidate(); }
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                var area = new Rectangle(0, 0, Width - 1, Height - 1);
                g.SmoothingMode = SmoothingMode.AntiAlias;

                using (var path = Modern.Rounded(area, 18))
                using (var brush = new LinearGradientBrush(area, Theme.Maroon, Color.FromArgb(165, 30, 30), 0F))
                {
                    g.FillPath(brush, path);
                    g.SetClip(path);
                    using (var gold = new SolidBrush(Color.FromArgb(55, Theme.Gold)))
                    {
                        g.FillEllipse(gold, Width - 330, -70, 220, 220);
                        g.FillEllipse(gold, Width - 190, 60, 130, 130);
                    }
                    g.ResetClip();
                }

                TextRenderer.DrawText(g, DateTime.Now.ToString("dddd, MMMM d").ToUpper(), Theme.Bold,
                    new Point(24, 18), Theme.Gold, TextFormatFlags.PreserveGraphicsClipping);
                TextRenderer.DrawText(g, _title, Title, new Point(20, 40), Color.White);
                TextRenderer.DrawText(g, _summary, Theme.Body, new Point(24, 88), Color.FromArgb(244, 226, 226));
            }
        }

        // A clickable figure with an icon. It paints itself, and works with Tab and Enter.
        private class Tile : Control
        {
            private static readonly Font Figure = new Font("Segoe UI", 24F, FontStyle.Bold);
            private static readonly Font Icon = new Font("Segoe MDL2 Assets", 15F);
            private readonly string _glyph;
            private readonly string _caption;
            private readonly Color _color;
            private string _value = "0";
            private string _note = "";
            private bool _alert;
            private bool _hover;

            public Tile(string glyph, string caption, Color color)
            {
                _glyph = glyph;
                _caption = caption;
                _color = color;
                Dock = DockStyle.Fill;
                Cursor = Cursors.Hand;
                TabStop = true;
                AccessibleRole = AccessibleRole.PushButton;
                AccessibleName = caption;
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                    ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                    ControlStyles.Selectable, true);
            }

            public void Show(string value, string note, bool alert = false)
            {
                _value = value;
                _note = note;
                _alert = alert;
                Invalidate();
            }

            protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
            protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
            protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
            protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

            protected override void OnKeyDown(KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) OnClick(EventArgs.Empty);
                base.OnKeyDown(e);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.Clear(Theme.Cream);
                Modern.Fill(g, new Rectangle(0, 0, Width - 1, Height - 1), 16, Color.White,
                    _hover || Focused ? _color : Theme.Line);

                var badge = new Rectangle(Width - 54, 14, 40, 40);
                Modern.Fill(g, badge, 12, Color.FromArgb(30, _color));
                TextRenderer.DrawText(g, _glyph, Icon, badge, _color,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

                TextRenderer.DrawText(g, _caption, Theme.Bold, new Point(14, 16), Theme.Muted);
                TextRenderer.DrawText(g, _value, Figure, new Point(12, 46), Theme.Ink);
                TextRenderer.DrawText(g, _note, Theme.Body, new Point(14, Height - 30),
                    _alert ? Theme.Accent : Theme.Muted);
            }
        }
    }
}
