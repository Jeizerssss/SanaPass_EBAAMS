using SanaPass_EBAAMS.DataRepo;
using SanaPass_EBAAMS.Helpers;
using SanaPass_EBAAMS.Interfaces;
using SanaPass_EBAAMS.Models;
using SanaPass_EBAAMS.Services;
using System;
using System.Drawing;
using System.Linq;

namespace SanaPass_EBAAMS.Forms.Borrower
{
    public class FinesPage : BorrowerPage
    {
        public FinesPage(User user, IRequestService requests, IEquipmentService equipment)
        {
            try
            {
                var factory = new MySqlConnectionFactory();
                var fines = new FineRepository(factory);
                var service = new FineService(fines, new RequestRepository(factory),
                    new PaymentHistoryRepository(factory), new TransactionLogRepository(factory));
                var mine = requests.getRequestsByUserId(user.userID).ToDictionary(r => r.requestID);
                var items = equipment.getAllEquipment().ToDictionary(i => i.equipmentID, i => i.eName);
                var rows = fines.getAll()
                    .Where(fine => mine.ContainsKey(fine.requestID))
                    .Select(fine => new { Fine = fine, Balance = service.getBalance(fine) })
                    .OrderByDescending(row => row.Balance > 0)
                    .ThenByDescending(row => row.Fine.fDate)
                    .ToList();
                double owed = rows.Sum(row => row.Balance);

                Heading("Fines", owed > 0
                    ? $"PHP {owed:N2} to pay. Settle it in cash with the staff."
                    : "You're all clear. Nothing to pay.");

                foreach (var row in rows)
                {
                    var card = new Card { Height = 84 };
                    var name = TextLabel(items.TryGetValue(mine[row.Fine.requestID].equipmentID, out string item)
                        ? item : "", 12F, Theme.Ink, true);
                    var detail = TextLabel($"Issued {row.Fine.fDate:MMM d, yyyy}  ·  Fine PHP {row.Fine.amount:N2}",
                        10F, Theme.Muted);
                    var balance = TextLabel(row.Balance > 0 ? $"PHP {row.Balance:N2} left" : "Paid", 12F,
                        row.Balance > 0 ? Theme.Accent : Theme.StatusColor("Paid"), true);
                    balance.TextAlign = ContentAlignment.MiddleRight;
                    name.SetBounds(18, 16, 420, 26);
                    detail.SetBounds(19, 46, 460, 22);
                    card.Controls.AddRange(new System.Windows.Forms.Control[] { name, detail, balance });
                    card.Resize += (sender, e) => balance.SetBounds(card.Width - 220, 27, 200, 30);
                    Add(card);
                }

                if (rows.Count == 0) Empty("Return items on time and undamaged to keep it this way.");
            }
            catch (Exception ex)
            {
                ShowError("load your fines", ex);
            }
        }
    }
}
