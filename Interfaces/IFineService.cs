using SanaPass_EBAAMS.Models;
using System;

namespace SanaPass_EBAAMS.Interfaces
{
    public interface IFineService
    {
        double assessReturnFine(int requestID, DateTime returnDate, bool damaged, int handledBy);
        double getBalance(Fine fine);
        bool processFinePayment(int requestID, double amountReceived, string pType, int handledBy);
    }
}
