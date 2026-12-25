-- Run once on databases created before request tracking was added to transaction logs.
ALTER TABLE transactionlogs
    ADD COLUMN requestID int(11) DEFAULT NULL AFTER tLdate,
    ADD KEY requestID (requestID),
    ADD CONSTRAINT transactionlogs_ibfk_1
        FOREIGN KEY (requestID) REFERENCES requests (requestID) ON DELETE SET NULL;
