-- Full schema for a new installation (create the sanapass_ebaams database first).
SET FOREIGN_KEY_CHECKS=0;
CREATE TABLE `categories` (
  `categoryID` int(11) NOT NULL AUTO_INCREMENT,
  `cName` varchar(100) NOT NULL,
  `cDesc` text DEFAULT NULL,
  PRIMARY KEY (`categoryID`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
CREATE TABLE `employees` (
  `employeeID` int(11) NOT NULL AUTO_INCREMENT,
  `userID` int(11) NOT NULL,
  `ePosition` varchar(50) NOT NULL,
  PRIMARY KEY (`employeeID`),
  KEY `userID` (`userID`),
  CONSTRAINT `employees_ibfk_1` FOREIGN KEY (`userID`) REFERENCES `users` (`userID`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
CREATE TABLE `equipments` (
  `equipmentID` int(11) NOT NULL AUTO_INCREMENT,
  `eName` varchar(150) NOT NULL,
  `eDesc` text DEFAULT NULL,
  `categoryID` int(11) NOT NULL,
  `locationID` int(11) NOT NULL,
  `eStatus` varchar(50) DEFAULT 'Available',
  `ePrice` double DEFAULT 0,
  `eCondition` varchar(50) DEFAULT 'Good',
  PRIMARY KEY (`equipmentID`),
  KEY `categoryID` (`categoryID`),
  KEY `locationID` (`locationID`),
  CONSTRAINT `equipments_ibfk_1` FOREIGN KEY (`categoryID`) REFERENCES `categories` (`categoryID`) ON DELETE CASCADE,
  CONSTRAINT `equipments_ibfk_2` FOREIGN KEY (`locationID`) REFERENCES `locations` (`locationID`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
CREATE TABLE `fines` (
  `fineID` int(11) NOT NULL AUTO_INCREMENT,
  `fDate` datetime DEFAULT current_timestamp(),
  `requestID` int(11) NOT NULL,
  `amount` decimal(10,2) NOT NULL,
  `fineStatus` varchar(50) DEFAULT 'Unpaid',
  PRIMARY KEY (`fineID`),
  KEY `requestID` (`requestID`),
  CONSTRAINT `fines_ibfk_1` FOREIGN KEY (`requestID`) REFERENCES `requests` (`requestID`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
CREATE TABLE `locations` (
  `locationID` int(11) NOT NULL AUTO_INCREMENT,
  `lName` varchar(100) NOT NULL,
  `lDesc` varchar(100) DEFAULT NULL,
  PRIMARY KEY (`locationID`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
CREATE TABLE `maintenance` (
  `maintenanceID` int(11) NOT NULL AUTO_INCREMENT,
  `mDate` datetime DEFAULT current_timestamp(),
  `equipmentID` int(11) NOT NULL,
  `mStatus` varchar(50) DEFAULT 'Pending',
  `mDesc` text NOT NULL,
  PRIMARY KEY (`maintenanceID`),
  KEY `equipmentID` (`equipmentID`),
  CONSTRAINT `maintenance_ibfk_1` FOREIGN KEY (`equipmentID`) REFERENCES `equipments` (`equipmentID`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
CREATE TABLE `paymenthistories` (
  `paymentHistoriesID` int(11) NOT NULL AUTO_INCREMENT,
  `pHDate` datetime DEFAULT current_timestamp(),
  `userID` int(11) NOT NULL,
  `fineID` int(11) DEFAULT NULL,
  `pHType` varchar(50) NOT NULL,
  `accountBalance` decimal(10,2) DEFAULT 0.00,
  `amountReceived` decimal(10,2) NOT NULL,
  `remainingBalance` decimal(10,2) DEFAULT 0.00,
  PRIMARY KEY (`paymentHistoriesID`),
  KEY `userID` (`userID`),
  KEY `fineID` (`fineID`),
  CONSTRAINT `paymenthistories_ibfk_1` FOREIGN KEY (`userID`) REFERENCES `users` (`userID`) ON DELETE CASCADE,
  CONSTRAINT `paymenthistories_ibfk_2` FOREIGN KEY (`fineID`) REFERENCES `fines` (`fineID`) ON DELETE SET NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
CREATE TABLE `requests` (
  `requestID` int(11) NOT NULL AUTO_INCREMENT,
  `rDate` datetime DEFAULT current_timestamp(),
  `userID` int(11) NOT NULL,
  `equipmentID` int(11) NOT NULL,
  `rLocation` varchar(50) DEFAULT NULL,
  `rDesc` text DEFAULT NULL,
  `rStatus` varchar(50) DEFAULT 'Pending',
  PRIMARY KEY (`requestID`),
  KEY `userID` (`userID`),
  KEY `equipmentID` (`equipmentID`),
  CONSTRAINT `requests_ibfk_1` FOREIGN KEY (`userID`) REFERENCES `users` (`userID`) ON DELETE CASCADE,
  CONSTRAINT `requests_ibfk_2` FOREIGN KEY (`equipmentID`) REFERENCES `equipments` (`equipmentID`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
CREATE TABLE `transactionlogs` (
  `transactionLogID` int(11) NOT NULL AUTO_INCREMENT,
  `tLdate` datetime DEFAULT current_timestamp(),
  `requestID` int(11) DEFAULT NULL,
  `equipmentID` int(11) DEFAULT NULL,
  `handledBy` int(11) DEFAULT NULL,
  `tLType` varchar(50) NOT NULL,
  PRIMARY KEY (`transactionLogID`),
  KEY `handledBy` (`handledBy`),
  KEY `equipmentID` (`equipmentID`),
  KEY `requestID` (`requestID`),
  CONSTRAINT `transactionlogs_ibfk_1` FOREIGN KEY (`requestID`) REFERENCES `requests` (`requestID`) ON DELETE SET NULL,
  CONSTRAINT `transactionlogs_ibfk_2` FOREIGN KEY (`handledBy`) REFERENCES `employees` (`employeeID`) ON DELETE CASCADE,
  CONSTRAINT `transactionlogs_ibfk_3` FOREIGN KEY (`equipmentID`) REFERENCES `equipments` (`equipmentID`) ON DELETE SET NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
CREATE TABLE `users` (
  `userID` int(11) NOT NULL AUTO_INCREMENT,
  `username` varchar(50) NOT NULL,
  `uPassword` varchar(255) NOT NULL,
  `uLName` varchar(50) NOT NULL,
  `uFName` varchar(50) NOT NULL,
  `uMName` varchar(50) DEFAULT NULL,
  `email` varchar(100) DEFAULT NULL,
  `contactNo` varchar(20) DEFAULT NULL,
  `uStatus` varchar(10) NOT NULL DEFAULT 'Pending',
  `uRole` varchar(25) NOT NULL,
  PRIMARY KEY (`userID`),
  UNIQUE KEY `username` (`username`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
SET FOREIGN_KEY_CHECKS=1;
