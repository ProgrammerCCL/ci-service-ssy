-- 1. Ensure no NULL values exist before making columns NOT NULL
UPDATE Employees SET ShopId = '' WHERE ShopId IS NULL;
UPDATE Employees SET Username = 'temp_user' WHERE Username IS NULL;
UPDATE Employees SET Pin = '0000' WHERE Pin IS NULL;
UPDATE Employees SET DisplayName = 'Unknown' WHERE DisplayName IS NULL;
UPDATE Employees SET IsManager = 0 WHERE IsManager IS NULL;

-- 2. Modify columns to NOT NULL
ALTER TABLE Employees ALTER COLUMN ShopId VARCHAR(64) NOT NULL;
ALTER TABLE Employees ALTER COLUMN Username VARCHAR(50) NOT NULL;
ALTER TABLE Employees ALTER COLUMN Pin VARCHAR(50) NOT NULL;
ALTER TABLE Employees ALTER COLUMN DisplayName VARCHAR(255) NOT NULL;
ALTER TABLE Employees ALTER COLUMN IsManager BIT NOT NULL;

-- 3. Add UNIQUE constraint for Username (if not already enforced)
ALTER TABLE Employees ADD CONSTRAINT UQ_Employees_Username UNIQUE (Username);

-- 4. Ensure IsManager has a DEFAULT 0
ALTER TABLE Employees ADD CONSTRAINT DF_Employees_IsManager DEFAULT 0 FOR IsManager;
