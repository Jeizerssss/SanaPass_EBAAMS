-- Run once on a new database. Does nothing if an admin already exists.
-- Sign in as setupadmin / ChangeMe123! and change the password right away.
INSERT INTO users (username, uPassword, uLName, uFName, uStatus, uRole)
SELECT 'setupadmin', '$2a$11$fxq2DswieHj0Zw0JOhauTOYt/kwgxQ/wi9ohIx3vVNQBk9SZMETdm', 'Admin', 'Setup', 'Active', 'Employee'
FROM DUAL
WHERE NOT EXISTS (SELECT 1 FROM employees WHERE ePosition = 'Admin')
  AND NOT EXISTS (SELECT 1 FROM users WHERE username = 'setupadmin');

INSERT INTO employees (userID, ePosition)
SELECT userID, 'Admin' FROM users
WHERE username = 'setupadmin'
  AND NOT EXISTS (SELECT 1 FROM employees WHERE ePosition = 'Admin');
