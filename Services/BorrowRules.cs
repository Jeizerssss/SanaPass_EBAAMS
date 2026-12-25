using System;
using System.Transactions;

namespace SanaPass_EBAAMS.Services
{
    // Borrowing limits, fine formulas and transaction settings live here.
    public static class BorrowRules
    {
        public const int AllowedDays = 3;
        public const double DailyLateRate = 50.0;
        public const double DamageFee = 500.0;

        public static int OverdueDays(DateTime borrowedOn, DateTime returnedOn)
        {
            return Math.Max(0, (int)Math.Ceiling((returnedOn - borrowedOn).TotalDays) - AllowedDays);
        }

        public static double FineAmount(DateTime borrowedOn, DateTime returnedOn, bool damaged)
        {
            return OverdueDays(borrowedOn, returnedOn) * DailyLateRate + (damaged ? DamageFee : 0);
        }

        // Everything saved inside the scope is kept only if Complete() is called.
        public static TransactionScope Transaction()
        {
            return new TransactionScope();
        }
    }
}
