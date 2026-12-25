using SanaPass_EBAAMS.DataRepo;
using SanaPass_EBAAMS.Services;
using System;
using System.Collections.Generic;
using System.Linq;

namespace SanaPass_EBAAMS.Forms
{
    // One line of work waiting on an employee.
    public class TaskRow
    {
        public string Action { get; set; }
        public string Borrower { get; set; }
        public string Item { get; set; }
        public string Detail { get; set; }
        public string Status { get; set; }
        public DateTime Date { get; set; }
        public int Priority { get; set; }
        public bool Overdue { get; set; }
    }

    // What the home pages show, read once so admin and staff agree.
    public class Workload
    {
        public List<TaskRow> Rows { get; private set; }
        public int ToApprove => Rows.Count(row => row.Status == "Pending Approval");
        public int ToRelease => Rows.Count(row => row.Status == "Pending Release");
        public int OnLoan => Rows.Count(IsLoan);
        public int Overdue => Rows.Count(row => row.Overdue);
        public int UnpaidFines { get; private set; }
        public double Owed { get; private set; }

        private static bool IsLoan(TaskRow row)
        {
            return row.Status == "Pending Return" || row.Status == "Issued";
        }

        public static Workload Load()
        {
            var factory = new MySqlConnectionFactory();
            var requests = new RequestRepository(factory);
            var logs = new TransactionLogRepository(factory);
            var names = new UserRepository(factory).getAll()
                .ToDictionary(user => user.userID, user => $"{user.uFName} {user.uLName}");
            var items = new EquipmentRepository(factory).getAll()
                .ToDictionary(item => item.equipmentID, item => item.eName);
            var releases = logs.getAll()
                .Where(log => log.tlType == "EQUIPMENT_ISSUED")
                .GroupBy(log => log.requestID)
                .ToDictionary(group => group.Key, group => group.Max(log => log.tlDate));

            var rows = new List<TaskRow>();

            foreach (var request in requests.getAll())
            {
                var row = new TaskRow
                {
                    Status = request.rStatus,
                    Borrower = names.TryGetValue(request.userID, out string name) ? name : "",
                    Item = items.TryGetValue(request.equipmentID, out string item) ? item : "",
                    Date = request.rDate,
                    Detail = $"Wanted {request.rDate:MMM d}"
                };

                if (request.rStatus == "Pending" || request.rStatus == "Pending Approval")
                {
                    row.Status = "Pending Approval";
                    row.Action = "Approve or reject";
                    row.Priority = 2;
                }
                else if (request.rStatus == "Pending Release")
                {
                    row.Action = "Release item";
                    row.Priority = 1;
                }
                else if (IsLoan(row))
                {
                    DateTime since = releases.TryGetValue(request.requestID, out DateTime released)
                        ? released : request.rDate;
                    int late = BorrowRules.OverdueDays(since, DateTime.Now);
                    row.Overdue = late > 0;
                    row.Action = row.Overdue ? "Overdue, follow up" : "Out on loan";
                    row.Detail = row.Overdue
                        ? $"{late} day(s) late"
                        : $"Due {since.AddDays(BorrowRules.AllowedDays):MMM d}";
                    row.Priority = row.Overdue ? 0 : 3;
                }
                else
                {
                    continue;
                }

                rows.Add(row);
            }

            var fines = new FineRepository(factory);
            var fineService = new FineService(fines, requests,
                new PaymentHistoryRepository(factory), logs);
            var balances = fines.getAll()
                .Select(fine => fineService.getBalance(fine))
                .Where(balance => balance > 0)
                .ToList();

            return new Workload
            {
                Rows = rows.OrderBy(row => row.Priority).ThenBy(row => row.Date).ToList(),
                UnpaidFines = balances.Count,
                Owed = balances.Sum()
            };
        }
    }
}
