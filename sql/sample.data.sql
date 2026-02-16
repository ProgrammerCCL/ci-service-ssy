insert into Employees(Id,ShopId,Username,Pin,DisplayName,isManager,"Permissions","Version") values('3d81a8da-6d5b-4c1a-b2f5-652d49a7bc4f','default-shop','manager01','123456','Manager-1',1,'MINI_POS,BACK_OFFICE,CASH_EXCHANGE,SALE,CASH_REPLENISH,CASH_DISPENSE,CASH_RECEIVE,COLLECT_MONEY,UNLOCK_CASSETTE,MANAGE_USER,RESET_MACHINE',0)
insert into Employees(Id,ShopId,Username,Pin,DisplayName,isManager,"Permissions","Version") values('7d5e1a4f-3b2d-4c6e-9a1f-8b4c6e2d1f7a','default-shop','staff01','123456','Staff-1',0,'MINI_POS,BACK_OFFICE,CASH_EXCHANGE,SALE',0)


insert into Inventory ("denom","value","stacker_min","refill_point","inventory","in_stacker") VALUES ('1000.00',1000,0,0,0,0);
insert into Inventory ("denom","value","stacker_min","refill_point","inventory","in_stacker") VALUES ('500.00',500,0,0,0,0);
insert into Inventory ("denom","value","stacker_min","refill_point","inventory","in_stacker") VALUES ('100.00',100,0,0,0,0);
insert into Inventory ("denom","value","stacker_min","refill_point","inventory","in_stacker") VALUES ('50.00',50,0,0,0,0);
insert into Inventory ("denom","value","stacker_min","refill_point","inventory","in_stacker") VALUES ('20.00',20,0,0,0,0);
insert into Inventory ("denom","value","stacker_min","refill_point","inventory","in_stacker") VALUES ('10.00',10,0,0,0,0);
insert into Inventory ("denom","value","stacker_min","refill_point","inventory","in_stacker") VALUES ('5.00',5,0,0,0,0);
insert into Inventory ("denom","value","stacker_min","refill_point","inventory","in_stacker") VALUES ('2.00',2,0,0,0,0);
insert into Inventory ("denom","value","stacker_min","refill_point","inventory","in_stacker") VALUES ('1.00',1,0,0,0,0);
insert into Inventory ("denom","value","stacker_min","refill_point","inventory","in_stacker") VALUES ('0.50',0.5,0,0,0,0);
insert into Inventory ("denom","value","stacker_min","refill_point","inventory","in_stacker") VALUES ('0.25',0.25,0,0,0,0);

-- Inserting machines for SET-A
INSERT INTO Machines (Id, ShopId, Name, Code, Model, McType, SerialNumber, SetCode, IpAddress, AllowPosIp, CollectionCapacity, CollectionCurrentInventory, CreatedAt, UpdatedAt, Version)
VALUES
('MACHINE001', 'default-shop', 'Note Machine A', 'NM-A', 'CI-10X', 'note', 'SN-001', 'SET-A', '192.168.1.10', '192.168.1.100', 1000, 500, GETDATE(), NULL, 1),
('MACHINE002', 'default-shop', 'Coin Machine A', 'CM-A', 'CI-10C', 'coin', 'SN-002', 'SET-A', '192.168.1.11', '192.168.1.101', 500, 200, GETDATE(), NULL, 1);

-- Inserting machines for SET-B
INSERT INTO Machines (Id, ShopId, Name, Code, Model, McType, SerialNumber, SetCode, IpAddress, AllowPosIp, CollectionCapacity, CollectionCurrentInventory, CreatedAt, UpdatedAt, Version)
VALUES
('MACHINE003', 'default-shop', 'Note Machine B', 'NM-B', 'CI-50B', 'note', 'SN-003', 'SET-B', '192.168.2.10', '192.168.2.100', 1200, 600, GETDATE(), NULL, 1),
('MACHINE004', 'default-shop', 'Coin Machine B', 'CM-B', 'CI-10C', 'coin', 'SN-004', 'SET-B', '192.168.2.11', '192.168.2.101', 600, 300, GETDATE(), NULL, 1);
