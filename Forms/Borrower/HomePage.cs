using SanaPass_EBAAMS.DataRepo;
using SanaPass_EBAAMS.Helpers;
using SanaPass_EBAAMS.Interfaces;
using SanaPass_EBAAMS.Models;
using SanaPass_EBAAMS.Services;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace SanaPass_EBAAMS.Forms.Borrower
{
    public class HomePage : BorrowerPage
    {
        public event Action BrowseRequested;
        public event Action RequestsRequested;
        public event Action FinesRequested;

        public HomePage(User user, IRequestService requests, IEquipmentService equipment)
        {
            try
            {
                var mine = requests.getRequestsByUserId(user.userID).ToList();
                var items = equipment.getAllEquipment().ToDictionary(item => item.equipmentID, item => item.eName);
                var open = mine.Where(request => request.rStatus == "Pending" ||
                    request.rStatus == "Pending Approval" || request.rStatus == "Pending Release" ||
                    request.rStatus == "Pending Return" || request.rStatus == "Issued").ToList();

                Heading($"Hi, {user.uFName}", open.Count == 0
                    ? "You have nothing borrowed or waiting. Ready when you are."
                    : $"You have {open.Count} item(s) in progress.");

                var browse = Action("Browse equipment  →", true, Theme.Cream, 210);
                browse.Height = 44;
                browse.Click += (sender, e) => BrowseRequested?.Invoke();
                var actions = new Panel { Height = 44 };
                actions.Controls.Add(browse);
                Add(actions, 22);

                double owed = Balance(mine);
                if (owed > 0) Add(FineNotice(owed), 22);

                var section = TextLabel("In progress", 13F, Theme.Ink, true);
                section.Height = 30;
                Add(section, 8);

                foreach (var request in open.OrderByDescending(request => request.rDate))
                {
                    Add(new RequestCard(request, items.TryGetValue(request.equipmentID, out string name) ? name : ""));
                }

                if (open.Count == 0) Empty("Nothing in progress yet.");

                var all = Action("See all requests", false, Theme.Cream, 170);
                all.Click += (sender, e) => RequestsRequested?.Invoke();
                var footer = new Panel { Height = 36 };
                footer.Controls.Add(all);
                Add(footer);
            }
            catch (Exception ex)
            {
                ShowError("load your home page", ex);
            }
        }

        private static double Balance(List<Request> mine)
        {
            var factory = new MySqlConnectionFactory();
            var fines = new FineRepository(factory);
            var service = new FineService(fines, new RequestRepository(factory),
                new PaymentHistoryRepository(factory), new TransactionLogRepository(factory));
            var ids = new HashSet<int>(mine.Select(request => request.requestID));

            return fines.getAll().Where(fine => ids.Contains(fine.requestID)).Sum(fine => service.getBalance(fine));
        }

        private Card FineNotice(double owed)
        {
            var card = new Card { Height = 70 };
            var label = TextLabel($"You have PHP {owed:N2} in unpaid fines.", 11F, Theme.Accent, true);
            label.SetBounds(20, 22, 420, 26);
            var view = Action("View fines", false, Color.White, 120);
            view.Click += (sender, e) => FinesRequested?.Invoke();
            card.Controls.Add(label);
            card.Controls.Add(view);
            card.Resize += (sender, e) => view.Location = new Point(card.Width - 138, 17);
            return card;
        }
    }
}
