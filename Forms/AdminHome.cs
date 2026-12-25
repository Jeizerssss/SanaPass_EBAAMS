using SanaPass_EBAAMS.DataRepo;
using SanaPass_EBAAMS.Helpers;
using SanaPass_EBAAMS.Interfaces;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace SanaPass_EBAAMS.Forms
{
    // The admin landing page: what needs approval and how the inventory stands.
    public class AdminHome : UserControl
    {
        private readonly TaskCard _approve = new TaskCard("TO APPROVE", "Review requests");
        private readonly TaskCard _accounts = new TaskCard("ACCOUNTS WAITING", "Approve accounts");
        private readonly TaskCard _loan = new TaskCard("OUT ON LOAN", "View requests");
        private readonly TaskCard _equipment = new TaskCard("TOTAL EQUIPMENT", "Manage equipment");
        private readonly TaskCard _available = new TaskCard("AVAILABLE NOW", "View equipment");
        private readonly TaskCard _collected = new TaskCard("FINES COLLECTED (PHP)", "View payments");
        private readonly IReportService _reports;
        private readonly DataGridView _tasks = new DataGridView();
        private readonly Label _checked = new Label();

        // Carries the request status to show.
        public event Action<string> RequestsRequested;
        public event Action AccountsRequested;
        public event Action EquipmentRequested;
        public event Action PaymentsRequested;

        public AdminHome(string firstName, IReportService reports)
        {
            AutoScaleMode = AutoScaleMode.None;
            _reports = reports;

            var refresh = new Button { Text = "Refresh" };
            refresh.Click += (sender, e) => LoadData();
            var export = new Button { Text = "Generate Report" };
            export.Click += ExportReport;
            var header = Theme.Header($"{Greeting()}, {firstName}",
                new Label { Text = DateTime.Now.ToString("dddd, MMMM d") }, _checked, export, refresh);

            var inventory = Row(_equipment, _available, _collected);
            var waiting = Row(_approve, _accounts, _loan);

            _approve.Click += (sender, e) => RequestsRequested?.Invoke("Pending Approval");
            _accounts.Click += (sender, e) => AccountsRequested?.Invoke();
            _loan.Click += (sender, e) => RequestsRequested?.Invoke("Pending Return");
            _equipment.Click += (sender, e) => EquipmentRequested?.Invoke();
            _available.Click += (sender, e) => EquipmentRequested?.Invoke();
            _collected.Click += (sender, e) => PaymentsRequested?.Invoke();

            var caption = new Label
            {
                Text = "Needs your attention  ·  double-click a row to open it",
                Dock = DockStyle.Top,
                Height = 36,
                Font = Theme.Bold,
                Padding = new Padding(16, 10, 0, 0)
            };

            SetupGrid();

            Controls.Add(_tasks);
            Controls.Add(caption);
            Controls.Add(inventory);
            Controls.Add(waiting);
            Controls.Add(header);
            _tasks.BringToFront();

            LoadData();
        }

        private static TableLayoutPanel Row(params TaskCard[] cards)
        {
            var row = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 146,
                ColumnCount = cards.Length,
                RowCount = 1,
                Padding = new Padding(8, 4, 8, 0)
            };
            row.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            for (int i = 0; i < cards.Length; i++)
            {
                row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F / cards.Length));
                row.Controls.Add(cards[i], i, 0);
            }

            return row;
        }

        private void ExportReport(object sender, EventArgs e)
        {
            try
            {
                string report = _reports.buildBusinessSummary();

                using (var dialog = new SaveFileDialog
                {
                    Title = "Export Business Summary",
                    Filter = "Text files (*.txt)|*.txt|CSV files (*.csv)|*.csv",
                    FileName = $"BusinessSummary_{DateTime.Now:yyyyMMdd_HHmmss}.txt"
                })
                {
                    if (dialog.ShowDialog(this) != DialogResult.OK) return;

                    File.WriteAllText(dialog.FileName, report, Encoding.UTF8);
                    MessageBox.Show("The business summary was exported successfully.", "Report Exported",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Unable to export the report: {ex.Message}", "Report Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static string Greeting()
        {
            int hour = DateTime.Now.Hour;
            return hour < 12 ? "Good morning" : hour < 18 ? "Good afternoon" : "Good evening";
        }

        private void SetupGrid()
        {
            Theme.Grid(_tasks);
            _tasks.AutoGenerateColumns = false;
            _tasks.MultiSelect = false;

            foreach (var (property, header, weight) in new[]
            {
                ("Action", "What to do", 130), ("Borrower", "Borrower", 100),
                ("Item", "Item", 150), ("Detail", "Details", 120)
            })
            {
                _tasks.Columns.Add(new DataGridViewTextBoxColumn
                {
                    Name = property,
                    DataPropertyName = property,
                    HeaderText = header,
                    FillWeight = weight
                });
            }

            // Overdue rows are named in words as well as colored.
            _tasks.CellFormatting += (sender, e) =>
            {
                if (e.RowIndex < 0 || e.ColumnIndex != 0 ||
                    !(_tasks.Rows[e.RowIndex].DataBoundItem is TaskRow row)) return;
                e.CellStyle.Font = Theme.Bold;
                e.CellStyle.ForeColor = e.CellStyle.SelectionForeColor =
                    row.Overdue ? Theme.Accent : Theme.Ink;
            };

            _tasks.CellDoubleClick += (sender, e) =>
            {
                if (e.RowIndex >= 0 && _tasks.Rows[e.RowIndex].DataBoundItem is TaskRow row)
                {
                    if (row.Status == null) AccountsRequested?.Invoke();
                    else RequestsRequested?.Invoke(row.Status);
                }
            };
        }

        private void LoadData()
        {
            try
            {
                var work = Workload.Load();
                var accounts = new UserRepository(new MySqlConnectionFactory()).getAll()
                    .Where(user => user.uStatus == "Pending")
                    .Select(user => new TaskRow
                    {
                        Action = "Approve account",
                        Borrower = $"{user.uFName} {user.uLName}",
                        Item = user.username,
                        Detail = "New registration"
                    })
                    .ToList();

                _approve.Show(work.ToApprove.ToString());
                _accounts.Show(accounts.Count.ToString());
                _loan.Show(work.OnLoan.ToString(), work.Overdue > 0 ? $"{work.Overdue} overdue" : null);
                _equipment.Show(_reports.getTotalEquipmentCount().ToString());
                _available.Show(_reports.getAvailableEquipmentCount().ToString());
                _collected.Show(_reports.getTotalFinesCollected().ToString("N2"),
                    work.Owed > 0 ? $"PHP {work.Owed:N2} still owed" : null);

                // Releasing is staff work, so it is not listed for admins.
                _tasks.DataSource = work.Rows
                    .Where(row => row.Overdue || row.Status == "Pending Approval")
                    .Concat(accounts)
                    .ToList();
                _checked.Text = "Updated " + DateTime.Now.ToString("h:mm tt");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Unable to load the dashboard: {ex.Message}", "Dashboard",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // A large clickable card. It paints itself, and works with Tab and Enter.
        private class TaskCard : Control
        {
            private static readonly Font Figure = new Font("Segoe UI", 28F, FontStyle.Bold);
            private readonly string _caption;
            private readonly string _link;
            private string _value = "0";
            private string _note;
            private bool _hover;

            public TaskCard(string caption, string link)
            {
                _caption = caption;
                _link = link;
                Dock = DockStyle.Fill;
                Margin = new Padding(8);
                Cursor = Cursors.Hand;
                TabStop = true;
                AccessibleRole = AccessibleRole.PushButton;
                AccessibleName = caption;
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                    ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                    ControlStyles.Selectable, true);
            }

            public void Show(string value, string note = null)
            {
                _value = value;
                _note = note;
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
                g.Clear(_hover ? Theme.GoldTint : Color.White);

                using (var gold = new SolidBrush(Theme.Gold))
                using (var line = new Pen(Focused ? Theme.Maroon : Theme.Line, Focused ? 2 : 1))
                {
                    g.DrawRectangle(line, 0, 0, Width - 1, Height - 1);
                    g.FillRectangle(gold, 0, 0, Width, 4);
                }

                Draw(g, _caption, Theme.Bold, Theme.Muted, 16);
                Draw(g, _value, Figure, Theme.Maroon, 34);
                if (_note != null) Draw(g, _note, Theme.Body, Theme.Accent, 82);
                Draw(g, _link + "  →", Theme.Body, Theme.Maroon, Height - 30);
            }

            private void Draw(Graphics g, string text, Font font, Color color, int top)
            {
                TextRenderer.DrawText(g, text, font, new Point(14, top), color);
            }
        }
    }
}
