using SanaPass_EBAAMS.Interfaces;
using SanaPass_EBAAMS.Models;
using System;
using System.Linq;

namespace SanaPass_EBAAMS.Services
{
    public class BorrowService : IBorrowService
    {
        private readonly IRequestRepository _requestRepository;
        private readonly IEquipmentRepository _equipmentRepository;
        private readonly ITransactionLogRepository _transactionLogRepository;
        private readonly IFineService _fineService;
        private readonly IMaintenanceRepository _maintenanceRepository;

        public BorrowService(
            IRequestRepository requestRepository,
            IEquipmentRepository equipmentRepository,
            ITransactionLogRepository transactionLogRepository,
            IFineService fineService,
            IMaintenanceRepository maintenanceRepository)
        {
            _requestRepository = requestRepository
                ?? throw new ArgumentNullException(nameof(requestRepository));
            _equipmentRepository = equipmentRepository
                ?? throw new ArgumentNullException(nameof(equipmentRepository));
            _transactionLogRepository = transactionLogRepository
                ?? throw new ArgumentNullException(nameof(transactionLogRepository));
            _fineService = fineService
                ?? throw new ArgumentNullException(nameof(fineService));
            _maintenanceRepository = maintenanceRepository
                ?? throw new ArgumentNullException(nameof(maintenanceRepository));
        }

        public bool approveRequest(int requestID, int handledBy)
        {
            Access.Require(Access.Admin, Access.Staff);

            using (var scope = BorrowRules.Transaction())
            {
                var request = Find(requestID, handledBy, "Pending Approval", "Pending");

                if (request == null ||
                    !IsAvailable(_equipmentRepository.getById(request.equipmentID)) ||
                    IsHeld(request) ||
                    !_requestRepository.updateStatus(requestID, "Pending Release") ||
                    !Log(requestID, handledBy, "REQUEST_APPROVED"))
                {
                    return false;
                }

                scope.Complete();
                return true;
            }
        }

        public bool rejectRequest(int requestID, int handledBy, string reason = null)
        {
            Access.Require(Access.Admin, Access.Staff);

            using (var scope = BorrowRules.Transaction())
            {
                var request = Find(requestID, handledBy, "Pending Approval", "Pending", "Pending Release");

                if (request == null)
                {
                    return false;
                }

                request.rStatus = "Rejected";

                // The reason is kept with the purpose so the borrower can read it.
                if (!string.IsNullOrWhiteSpace(reason))
                {
                    request.rDesc = $"{request.rDesc} (Rejected: {reason.Trim()})".Trim();
                }

                if (!_requestRepository.update(request) ||
                    !Log(requestID, handledBy, "REQUEST_REJECTED"))
                {
                    return false;
                }

                scope.Complete();
                return true;
            }
        }

        public bool releaseEquipment(int requestID, int handledBy)
        {
            Access.Require(Access.Staff);

            using (var scope = BorrowRules.Transaction())
            {
                var request = Find(requestID, handledBy, "Pending Release");

                if (request == null)
                {
                    return false;
                }

                var equipment = _equipmentRepository.getById(request.equipmentID);

                if (!IsAvailable(equipment) ||
                    !_equipmentRepository.updateStatus(equipment.equipmentID, "Issued") ||
                    !_requestRepository.updateStatus(requestID, "Pending Return") ||
                    !Log(requestID, handledBy, "EQUIPMENT_ISSUED"))
                {
                    return false;
                }

                scope.Complete();
                return true;
            }
        }

        public bool processReturn(int requestID, int handledBy, string eCondition, DateTime returnDate)
        {
            Access.Require(Access.Staff);

            using (var scope = BorrowRules.Transaction())
            {
                // Items already out under the old flow have status "Issued".
                var request = Find(requestID, handledBy, "Pending Return", "Issued");
                var equipment = request == null ? null : _equipmentRepository.getById(request.equipmentID);

                if (equipment == null)
                {
                    return false;
                }

                bool damaged = string.Equals(eCondition, "Damaged", StringComparison.OrdinalIgnoreCase);

                _fineService.assessReturnFine(requestID, returnDate, damaged, handledBy);

                equipment.eStatus = damaged ? "Under Maintenance" : "Available";
                equipment.eCondition = damaged ? "Damaged" : equipment.eCondition;

                if (!_equipmentRepository.update(equipment))
                {
                    return false;
                }

                if (damaged && !_maintenanceRepository.add(new Maintenance
                {
                    mDate = DateTime.Now,
                    equipmentID = equipment.equipmentID,
                    mStatus = "Under Maintenance",
                    mDesc = $"Item returned damaged from Request #{requestID}."
                }))
                {
                    return false;
                }

                if (!_requestRepository.updateStatus(requestID, "Returned") ||
                    !Log(requestID, handledBy, "EQUIPMENT_RETURNED"))
                {
                    return false;
                }

                scope.Complete();
                return true;
            }
        }

        private Request Find(int requestID, int handledBy, params string[] statuses)
        {
            if (requestID <= 0 || handledBy <= 0)
            {
                return null;
            }

            var request = _requestRepository.getById(requestID);

            return request != null &&
                statuses.Contains(request.rStatus, StringComparer.OrdinalIgnoreCase)
                    ? request
                    : null;
        }

        // One approved or issued request at a time holds an item.
        private bool IsHeld(Request request)
        {
            return _requestRepository.getAll().Any(other =>
                other.equipmentID == request.equipmentID &&
                other.requestID != request.requestID &&
                (other.rStatus == "Pending Release" ||
                 other.rStatus == "Pending Return" ||
                 other.rStatus == "Issued"));
        }

        private static bool IsAvailable(Equipment equipment)
        {
            return equipment != null &&
                string.Equals(equipment.eStatus, "Available", StringComparison.OrdinalIgnoreCase);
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
