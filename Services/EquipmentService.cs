using MySql.Data.MySqlClient;
using SanaPass_EBAAMS.DataRepo;
using SanaPass_EBAAMS.Interfaces;
using SanaPass_EBAAMS.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SanaPass_EBAAMS.Services
{
    public class EquipmentService : IEquipmentService
    {
        private readonly IEquipmentRepository _equipmentRepository;

        private readonly ITransactionLogRepository _transactionLogRepository;

        public EquipmentService(
            IEquipmentRepository equipmentRepository,
            ITransactionLogRepository transactionLogRepository)
        {
            _equipmentRepository = equipmentRepository
                ?? throw new ArgumentNullException(nameof(equipmentRepository));
            _transactionLogRepository = transactionLogRepository
                ?? throw new ArgumentNullException(nameof(transactionLogRepository));
        }

        public bool registerEquipment(Equipment equipment)
        {
            Access.Require(Access.Admin);

            if (equipment == null || string.IsNullOrWhiteSpace(equipment.eName))
                return false;

            return _equipmentRepository.add(equipment);
        }

        public bool updateEquipmentDetails(Equipment equipment)
        {
            Access.Require(Access.Admin, Access.Staff);

            if (equipment == null || equipment.equipmentID <= 0)
                return false;

            using (var scope = BorrowRules.Transaction())
            {
                var previous = _equipmentRepository.getById(equipment.equipmentID);

                if (previous == null)
                    return false;

                // Staff may change status and condition only, and cannot retire.
                if (Access.Role == Access.Staff &&
                    (previous.eName != equipment.eName ||
                     previous.eDesc != equipment.eDesc ||
                     previous.categoryID != equipment.categoryID ||
                     previous.locationID != equipment.locationID ||
                     (equipment.eStatus == "Retired" && previous.eStatus != "Retired")))
                {
                    throw new UnauthorizedAccessException("Staff can change status and condition only.");
                }

                bool changed = previous.eStatus != equipment.eStatus ||
                    previous.eCondition != equipment.eCondition;

                if (!_equipmentRepository.update(equipment) ||
                    (changed && !logEquipmentEvent(equipment.equipmentID, "EQUIPMENT_STATUS_CHANGED")))
                {
                    return false;
                }

                scope.Complete();
                return true;
            }
        }

        public bool logEquipmentEvent(int equipmentID, string type)
        {
            Access.Require(Access.Admin, Access.Staff);

            return _transactionLogRepository.add(new TransactionLog
            {
                tlDate = DateTime.Now,
                equipmentID = equipmentID,
                handledBy = Access.EmployeeID,
                tlType = type
            });
        }

        public bool retireEquipment(int equipmentID)
        {
            Access.Require(Access.Admin);

            if (equipmentID <= 0)
                return false;

            // Deleting the row would cascade to its requests and fines.
            using (var scope = BorrowRules.Transaction())
            {
                if (!_equipmentRepository.updateStatus(equipmentID, "Retired") ||
                    !logEquipmentEvent(equipmentID, "EQUIPMENT_RETIRED"))
                {
                    return false;
                }

                scope.Complete();
                return true;
            }
        }

        public IEnumerable<Equipment> searchAvailableEquipment(string keyword)
        {
            if (string.IsNullOrWhiteSpace(keyword))
                return _equipmentRepository.getAll();

            return _equipmentRepository.getByName(keyword);
        }

        public IEnumerable<Equipment> getEquipmentByCategory(int categoryID)
        {
            if (categoryID <= 0)
                return new List<Equipment>();

            return _equipmentRepository.getByCategory(categoryID);
        }

        public IEnumerable<Equipment> getAllEquipment()
        {
            return _equipmentRepository.getAll();
        }

        public Equipment getEquipmentById(int equipmentID)
        {
            if (equipmentID <= 0)
            {
                return null;
            }

            return _equipmentRepository.getById(equipmentID);
        }
    }
}
