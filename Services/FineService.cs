using SanaPass_EBAAMS.Interfaces;
using SanaPass_EBAAMS.Models;
using System;
using System.Linq;

namespace SanaPass_EBAAMS.Services
{
    public class FineService : IFineService
    {
        private readonly IFineRepository _fineRepository;
        private readonly IRequestRepository _requestRepository;
        private readonly IPaymentHistoryRepository _paymentHistoryRepository;
        private readonly ITransactionLogRepository _transactionLogRepository;

        public FineService(
            IFineRepository fineRepository,
            IRequestRepository requestRepository,
            IPaymentHistoryRepository paymentHistoryRepository,
            ITransactionLogRepository transactionLogRepository)
        {
            _fineRepository = fineRepository ?? throw new ArgumentNullException(nameof(fineRepository));
            _requestRepository = requestRepository ?? throw new ArgumentNullException(nameof(requestRepository));
            _paymentHistoryRepository = paymentHistoryRepository ?? throw new ArgumentNullException(nameof(paymentHistoryRepository));
            _transactionLogRepository = transactionLogRepository ?? throw new ArgumentNullException(nameof(transactionLogRepository));
        }

        // Charges for lateness and damage together, once per request.
        public double assessReturnFine(int requestID, DateTime returnDate, bool damaged, int handledBy)
        {
            using (var scope = BorrowRules.Transaction())
            {
                var request = _requestRepository.getById(requestID);
                if (request == null) return 0.0;

                var existing = _fineRepository.getByRequestId(requestID);
                if (existing != null)
                {
                    scope.Complete();
                    return existing.amount;
                }

                // Counted from release; older records fall back to the request date.
                DateTime borrowedOn = _transactionLogRepository
                    .getByRequestId(requestID)
                    .Where(log => log.tlType == "EQUIPMENT_ISSUED")
                    .Select(log => (DateTime?)log.tlDate)
                    .Max() ?? request.rDate;

                double amount = BorrowRules.FineAmount(borrowedOn, returnDate, damaged);

                if (amount > 0)
                {
                    bool saved = _fineRepository.add(new Fine
                    {
                        fDate = DateTime.Now,
                        requestID = requestID,
                        amount = amount,
                        fineStatus = "Unpaid"
                    }) && Log(requestID, handledBy, "FINE_ISSUED");

                    if (!saved) throw new InvalidOperationException("The fine could not be saved.");
                }

                scope.Complete();
                return amount;
            }
        }

        public double getBalance(Fine fine)
        {
            if (fine == null || fine.fineStatus == "Paid") return 0.0;

            double paid = _paymentHistoryRepository.getAll()
                .Where(payment => payment.fineID == fine.fineID)
                .Sum(payment => payment.amountReceived);

            return Math.Max(0, Math.Round(fine.amount - paid, 2));
        }

        public bool processFinePayment(int requestID, double amountReceived, string pType, int handledBy)
        {
            Access.Require(Access.Staff);

            using (var scope = BorrowRules.Transaction())
            {
                var request = _requestRepository.getById(requestID);
                var fine = request == null ? null : _fineRepository.getByRequestId(requestID);
                double balance = getBalance(fine);
                amountReceived = Math.Round(amountReceived, 2);

                if (balance <= 0 || amountReceived <= 0 || amountReceived > balance)
                {
                    return false;
                }

                double remaining = Math.Round(balance - amountReceived, 2);

                if (!_paymentHistoryRepository.add(new PaymentHistory
                    {
                        pDate = DateTime.Now,
                        userID = request.userID,
                        fineID = fine.fineID,
                        pHType = pType,
                        accountBalance = balance,
                        amountReceived = amountReceived,
                        remainingBalance = remaining
                    }) ||
                    !_fineRepository.updateStatus(fine.fineID, remaining == 0 ? "Paid" : "Partial") ||
                    !Log(requestID, handledBy, "FINE_PAYMENT_RECEIVED"))
                {
                    return false;
                }

                scope.Complete();
                return true;
            }
        }

        private bool Log(int requestID, int handledBy, string type)
        {
            return _transactionLogRepository.add(new TransactionLog
            {
                tlDate = DateTime.Now,
                requestID = requestID,
                handledBy = handledBy,
                tlType = type
            });
        }
    }
}
