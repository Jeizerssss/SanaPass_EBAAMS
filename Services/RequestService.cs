using SanaPass_EBAAMS.Interfaces;
using SanaPass_EBAAMS.Models;
using System;
using System.Collections.Generic;

namespace SanaPass_EBAAMS.Services
{
    public class RequestService : IRequestService
    {
        private readonly IRequestRepository _requestRepository;
        private readonly IEquipmentRepository _equipmentRepository;
        private readonly ITransactionLogRepository _transactionLogRepository;

        public RequestService(
            IRequestRepository requestRepository,
            IEquipmentRepository equipmentRepository = null,
            ITransactionLogRepository transactionLogRepository = null)
        {
            _requestRepository =
                requestRepository
                ?? throw new ArgumentNullException(nameof(requestRepository));

            _equipmentRepository = equipmentRepository;
            _transactionLogRepository = transactionLogRepository;
        }

        public IEnumerable<Request> getAllRequests()
        {
            return _requestRepository.getAll();
        }

        public IEnumerable<Request> getRequestsByUserId(int userId)
        {
            if (userId <= 0)
            {
                return new List<Request>();
            }

            return _requestRepository.getByUserId(userId);
        }

        public bool createRequest(Request request)
        {
            Access.Require(Access.Borrower);

            if (request == null ||
                request.userID <= 0 ||
                request.equipmentID <= 0 ||
                string.IsNullOrWhiteSpace(request.rLocation))
            {
                return false;
            }

            if (_equipmentRepository != null)
            {
                Equipment equipment =
                    _equipmentRepository.getById(request.equipmentID);

                if (equipment == null ||
                    !IsStatus(equipment.eStatus, "Available"))
                {
                    return false;
                }
            }

            request.rStatus = "Pending Approval";

            // The borrower may pick a later borrow date, never an earlier one.
            if (request.rDate.Date <= DateTime.Today)
            {
                request.rDate = DateTime.Now;
            }

            using (var scope = BorrowRules.Transaction())
            {
                if (!_requestRepository.add(request) ||
                    !Log(request.requestID, "REQUEST_SUBMITTED"))
                {
                    return false;
                }

                scope.Complete();
                return true;
            }
        }

        public bool cancelRequest(int requestId, int userId)
        {
            Access.Require(Access.Borrower);

            if (requestId <= 0 || userId <= 0)
            {
                return false;
            }

            Request request =
                _requestRepository.getById(requestId);

            if (request == null ||
                request.userID != userId)
            {
                return false;
            }

            bool canCancel =
                IsStatus(request.rStatus, "Pending") ||
                IsStatus(request.rStatus, "Pending Approval") ||
                IsStatus(request.rStatus, "Pending Release");

            if (!canCancel)
            {
                return false;
            }

            using (var scope = BorrowRules.Transaction())
            {
                if (!_requestRepository.updateStatus(requestId, "Cancelled") ||
                    !Log(requestId, "REQUEST_CANCELLED"))
                {
                    return false;
                }

                scope.Complete();
                return true;
            }
        }

        // Borrower actions have no employee, so handledBy stays empty.
        private bool Log(int requestID, string type)
        {
            return _transactionLogRepository == null ||
                _transactionLogRepository.add(new TransactionLog
                {
                    tlDate = DateTime.Now,
                    requestID = requestID,
                    tlType = type
                });
        }

        private static bool IsStatus(
            string actualStatus,
            string expectedStatus)
        {
            return string.Equals(
                actualStatus,
                expectedStatus,
                StringComparison.OrdinalIgnoreCase);
        }
    }
}
