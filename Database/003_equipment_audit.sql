-- Lets the audit log record changes to equipment, not only to requests.
ALTER TABLE transactionlogs
    ADD COLUMN equipmentID int(11) DEFAULT NULL AFTER requestID,
    ADD KEY equipmentID (equipmentID),
    ADD CONSTRAINT transactionlogs_ibfk_3
        FOREIGN KEY (equipmentID) REFERENCES equipments (equipmentID) ON DELETE SET NULL;
