-- Run once after 001. Links payments to fines and allows log entries made by borrowers.
ALTER TABLE paymenthistories
    ADD COLUMN fineID int(11) DEFAULT NULL AFTER userID,
    ADD KEY fineID (fineID),
    ADD CONSTRAINT paymenthistories_ibfk_2
        FOREIGN KEY (fineID) REFERENCES fines (fineID) ON DELETE SET NULL;

ALTER TABLE transactionlogs
    MODIFY handledBy int(11) DEFAULT NULL;
