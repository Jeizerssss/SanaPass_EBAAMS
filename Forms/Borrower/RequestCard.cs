using SanaPass_EBAAMS.DataRepo;
using SanaPass_EBAAMS.Helpers;
using SanaPass_EBAAMS.Models;
using SanaPass_EBAAMS.Services;
using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace SanaPass_EBAAMS.Forms.Borrower
{
    // One request in plain words, with how far along it is.
    public class RequestCard : Card
    {
        private static readonly Font Title = new Font("Segoe UI", 12F, FontStyle.Bold);
        private static readonly string[] Steps = { "Requested", "Approved", "With you", "Returned" };
        private readonly string _item;
        private readonly string _detail;
        private readonly string _status;
        private readonly Color _color;
        private readonly int _step;

        public RequestCard(Request request, string item, Button cancel = null)
        {
            _item = item;
            _detail = $"{request.rDate:MMM d, yyyy}  ·  {request.rDesc}";
            _color = Theme.StatusColor(request.rStatus);
            _status = request.rStatus;
            _step = -1;

            switch (request.rStatus)
            {
                case "Pending":
                case "Pending Approval":
                    _status = "Waiting for approval";
                    _step = 0;
                    break;
                case "Pending Release":
                    _status = "Ready for pickup";
                    _step = 1;
                    break;
                case "Pending Return":
                case "Issued":
                    _status = Due(request, out bool late);
                    _color = late ? Theme.Accent : Theme.StatusColor("Pending Return");
                    _step = 2;
                    break;
                case "Returned":
                    _step = 3;
                    break;
            }

            Height = _step >= 0 && _step < 3 ? 132 : 84;

            if (cancel != null)
            {
                Controls.Add(cancel);
                Resize += (sender, e) => cancel.Location = new Point(Width - cancel.Width - 18, 40);
            }
        }

        private static string Due(Request request, out bool late)
        {
            DateTime since = new TransactionLogRepository(new MySqlConnectionFactory())
                .getByRequestId(request.requestID)
                .Where(log => log.tlType == "EQUIPMENT_ISSUED")
                .Select(log => (DateTime?)log.tlDate)
                .Max() ?? request.rDate;
            int days = BorrowRules.OverdueDays(since, DateTime.Now);
            late = days > 0;
            return late ? $"Overdue by {days} day(s)" : $"Return by {since.AddDays(BorrowRules.AllowedDays):MMM d}";
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            var flags = TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;

            TextRenderer.DrawText(g, _item, Title, new Rectangle(20, 16, Width - 240, 26), Theme.Ink, flags);
            TextRenderer.DrawText(g, _detail, Theme.Body, new Rectangle(20, 46, Width - 200, 22), Theme.Muted, flags);

            int chipWidth = TextRenderer.MeasureText(_status, Theme.Bold).Width + 24;
            Modern.Chip(g, new Rectangle(Width - chipWidth - 24, 8, chipWidth + 12, 32), _status, _color);

            if (_step < 0 || _step >= 3) return;

            int part = (Width - 40) / Steps.Length;
            for (int i = 0; i < Steps.Length; i++)
            {
                var bar = new Rectangle(20 + i * part, 88, part - 8, 6);
                Modern.Fill(g, bar, 3, i <= _step ? Theme.Maroon : Theme.Line);
                TextRenderer.DrawText(g, Steps[i], i == _step ? Theme.Bold : Theme.Body,
                    new Point(16 + i * part, 101), i <= _step ? Theme.Ink : Theme.Muted);
            }
        }
    }
}
