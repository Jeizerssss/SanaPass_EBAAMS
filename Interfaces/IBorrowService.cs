using System;

namespace SanaPass_EBAAMS.Interfaces
{
    public interface IBorrowService
    {
        bool approveRequest(int requestID, int handledBy);
        bool rejectRequest(int requestID, int handledBy, string reason = null);
        bool releaseEquipment(int requestID, int handledBy);
        bool processReturn(
            int requestID,
            int handledBy,
            string eCondition,
            DateTime returnDate);
    }
}
