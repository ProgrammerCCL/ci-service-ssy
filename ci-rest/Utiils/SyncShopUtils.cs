using Microsoft.EntityFrameworkCore;
using MyApi.CwtModel;
using MyApi.Model;
using Newtonsoft.Json;

namespace MyApi.Utils
{
    public class DatabaseUpdateUtils
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger _logger;

        public DatabaseUpdateUtils(ApplicationDbContext context, ILogger logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task UpdateShop(CwtShopData shopData)
        {
            var shop = await _context.Shops.FirstOrDefaultAsync(s => s.Id == shopData.Id);
            if (shop == null)
            {
                shop = new Shop
                {
                    Id = shopData.Id,
                    Name = shopData.Name,
                    Code = shopData.Code,
                    Address = shopData.Address ?? string.Empty,
                    BillerName = shopData.BillerName ?? string.Empty,
                    BillerTaxId = shopData.BillerTaxId ?? string.Empty,
                    PostCode = shopData.PostCode ?? string.Empty,
                    LastSignIn = shopData.LastSignIn,
                    OrganizationId = shopData.Organization.Id,
                    OrganizationName = shopData.Organization.Name,
                    OwnerId = shopData.Owner.Id,
                    OwnerDisplayName = shopData.Owner.DisplayName,
                };
                _context.Shops.Add(shop);
                _logger.LogInformation($"New shop added: {shopData.Name}");
            }
            else
            {
                shop.Name = shopData.Name;
                shop.Code = shopData.Code;
                shop.Address = shopData.Address ?? string.Empty;
                shop.BillerName = shopData.BillerName ?? string.Empty;
                shop.BillerTaxId = shopData.BillerTaxId ?? string.Empty;
                shop.PostCode = shopData.PostCode ?? string.Empty;
                shop.LastSignIn = shopData.LastSignIn;
                shop.OrganizationId = shopData.Organization.Id;
                _logger.LogInformation($"Shop updated: {shopData.Name}");
            }

            await _context.SaveChangesAsync();
        }

        public async Task UpdateEmployees(List<CwtEmployee> employees,string shopId)
        {
            // Get a list of existing employee IDs from the database
            var existingEmployeeIds = await _context.Employees.Select(e => e.Id).ToListAsync();

            // Extract the IDs from the incoming list of employees for easy comparison
            var incomingEmployeeIds = employees.Select(e => e.Id).ToList();

            // Find employees in the database that are not in the incoming list
            var employeesToDelete = existingEmployeeIds.Except(incomingEmployeeIds).ToList();

            // Delete employees that are no longer in the incoming data
            if (employeesToDelete.Any())
            {
                var employeesForDeletion = await _context.Employees
                    .Where(e => employeesToDelete.Contains(e.Id))
                    .ToListAsync();

                _context.Employees.RemoveRange(employeesForDeletion);
                _logger.LogInformation($"Removed {employeesForDeletion.Count} employees that are no longer in the sync data.");
            }

            // Process incoming employee data to add or update records
            foreach (var employeeData in employees)
            {
                var employee = await _context.Employees.FirstOrDefaultAsync(e => e.Id == employeeData.Id);
                var permissionsCsv = string.Join(",", employeeData.Permissions);  // Convert array to comma-delimited string

                if (employee == null)
                {
                    employee = new Employee
                    {
                        Id = employeeData.Id,
                        ShopId = shopId,
                        Username = employeeData.Username,
                        Pin = employeeData.Pin,
                        DisplayName = employeeData.DisplayName,
                        IsManager = employeeData.IsManager,
                        Permissions = permissionsCsv
                    };
                    _context.Employees.Add(employee);
                    _logger.LogInformation($"New employee added: {employeeData.DisplayName}");
                }
                else
                {
                    employee.ShopId = shopId;
                    employee.Username = employeeData.Username;
                    employee.Pin = employeeData.Pin;
                    employee.DisplayName = employeeData.DisplayName;
                    employee.IsManager = employeeData.IsManager;
                    employee.Permissions = permissionsCsv;
                    _logger.LogInformation($"Employee updated: {employeeData.DisplayName}");
                }
            }

            // Save all changes in a single transaction
            await _context.SaveChangesAsync();
            _logger.LogInformation("Employee sync completed.");
        }

        public async Task UpdateMachines(List<CwtMachine> machines, string shopId)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                // Step 1: Get the list of existing machine IDs for the given shop from the database
                var existingMachineIds = await _context.Machine
                    .Where(m => m.ShopId == shopId)
                    .Select(m => m.Id)
                    .ToListAsync();

                // Step 2: Extract the incoming machine IDs for comparison
                var incomingMachineIds = machines.Select(m => m.Id).ToList();

                // Step 3: Find machines in the database that are not in the incoming list and need deletion
                var machinesToDeleteIds = existingMachineIds.Except(incomingMachineIds).ToList();
                
                if (machinesToDeleteIds.Any())
                {
                    var machinesToDelete = await _context.Machine
                        .Where(m => machinesToDeleteIds.Contains(m.Id))
                        .ToListAsync();

                    _context.Machine.RemoveRange(machinesToDelete);
                    _logger.LogInformation($"Removed {machinesToDelete.Count} machines that are no longer in the sync data for shopId: {shopId}");
                }

                // Step 4: Process incoming machine data to add or update records
                foreach (var machineData in machines)
                {
                    var machine = await _context.Machine.FirstOrDefaultAsync(m => m.Id == machineData.Id && m.ShopId == shopId);

                    if (machine == null)
                    {
                        machine = new Machine
                        {
                            Id = machineData.Id,
                            ShopId = shopId,
                            Name = machineData.McName,
                            Code = machineData.McCode,
                            Model = machineData.McModel,
                            McType = machineData.McType,
                            SerialNumber = machineData.SerialNumber,
                            SetCode = machineData.McSetCode,
                            IpAddress = machineData.IpAddress,
                            AllowPosIp = machineData.AllowPosIp,
                            CollectionCapacity = machineData.CollectionCassette?.Capacity ?? 0,
                            CollectionCurrentInventory = machineData.CollectionCassette?.CurrentInventory ?? 0
                        };
                        _context.Machine.Add(machine);
                        _logger.LogInformation($"New machine added: {machineData.McName} (Id: {machineData.Id}) for shopId: {shopId}");
                    }
                    else
                    {
                        machine.Name = machineData.McName;
                        machine.Code = machineData.McCode;
                        machine.Model = machineData.McModel;
                        machine.McType = machineData.McType;
                        machine.SerialNumber = machineData.SerialNumber;
                        machine.SetCode = machineData.McSetCode;
                        machine.IpAddress = machineData.IpAddress;
                        machine.AllowPosIp = machineData.AllowPosIp;
                        machine.CollectionCapacity = machineData.CollectionCassette?.Capacity ?? 0;
                        machine.CollectionCurrentInventory = machineData.CollectionCassette?.CurrentInventory ?? 0;
                        _logger.LogInformation($"Machine updated: {machineData.McName} (Id: {machineData.Id}) for shopId: {shopId}");
                    }
                }

                // Step 5: Save all changes in a single transaction
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
                _logger.LogInformation("Machine sync completed successfully.");
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "An error occurred during the machine sync transaction.");
                throw;
            }
        }

    }
}
