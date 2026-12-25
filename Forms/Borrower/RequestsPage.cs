using SanaPass_EBAAMS.Helpers;
using SanaPass_EBAAMS.Interfaces;
using SanaPass_EBAAMS.Models;
using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace SanaPass_EBAAMS.Forms.Borrower
{
    public class RequestsPage : BorrowerPage
    {
        private readonly User _user;
        private readonly IRequestService _requests;
        private readonly IEquipmentService _equipment;
        private bool _history;

        public RequestsPage(User user, IRequestService requests, IEquipmentService equipment)
        {
            _user = user;
            _requests = requests;
            _equipment = equipment;
            Render();
        }

        private void Render()
        {
            try
            {
                Column.SuspendLayout();
                Clear();
                Heading("My requests", "Follow each request from approval to return.");

                var tabs = new Panel { Height = 36 };
                var current = Action("Current", !_history, Theme.Cream, 110);
                var past = Action("History", _history, Theme.Cream, 110);
                past.Left = 118;
                current.Click += (sender, e) => Switch(false);
                past.Click += (sender, e) => Switch(true);
                tabs.Controls.Add(current);
                tabs.Controls.Add(past);
                Add(tabs, 16);

                var items = _equipment.getAllEquipment().ToDictionary(item => item.equipmentID, item => item.eName);
                var shown = _requests.getRequestsByUserId(_user.userID)
                    .Where(r => (r.rStatus == "Returned" || r.rStatus == "Rejected" ||
                        r.rStatus == "Cancelled") == _history)
                    .OrderByDescending(r => r.rDate)
                    .ToList();

                foreach (var request in shown)
                {
                    Button cancel = null;

                    if (request.rStatus == "Pending" || request.rStatus == "Pending Approval" ||
                        request.rStatus == "Pending Release")
                    {
                        cancel = Action("Cancel", false, Color.White, 100);
                        cancel.Click += (sender, e) => Cancel(request);
                    }

                    Add(new RequestCard(request,
                        items.TryGetValue(request.equipmentID, out string name) ? name : "", cancel));
                }

                if (shown.Count == 0) Empty(_history ? "No past requests yet." : "No current requests.");

                Column.ResumeLayout();
                Arrange();
            }
            catch (Exception ex)
            {
                Column.ResumeLayout();
                ShowError("load your requests", ex);
            }
        }

        // Deferred: the button being clicked is about to be replaced.
        private void Switch(bool history)
        {
            _history = history;
            BeginInvoke((Action)Render);
        }

        private void Cancel(Request request)
        {
            if (MessageBox.Show("Cancel this request?", "Cancel request",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            {
                return;
            }

            try
            {
                if (!_requests.cancelRequest(request.requestID, _user.userID))
                {
                    MessageBox.Show("This request can no longer be cancelled.", "SanaPass",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }

                BeginInvoke((Action)Render);
            }
            catch (Exception ex)
            {
                ShowError("cancel the request", ex);
            }
        }
    }
}
