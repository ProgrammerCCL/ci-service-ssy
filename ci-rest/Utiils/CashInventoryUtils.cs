using MyApi.Model;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace MyApi.Utils
{
    public class InventoryUtils
    {
        private readonly ApplicationDbContext _context;
        private readonly string? _machineIP = null;
        private readonly bool _isWithMachine = false;
        private readonly int _noteCassetteCap = 1;
        private readonly int _coinCassetteCap = 1;
        private readonly int _minNoteValue = 20;

        public InventoryUtils(ApplicationDbContext context,IConfiguration configuration)
        {
            _context = context;
            _isWithMachine = configuration.GetValue<bool>("MachineSetting:withMachine") == true;
            _machineIP = configuration.GetValue<string>("MachineSetting:machineIp");
            _noteCassetteCap = configuration.GetValue<int>("MachineSetting:noteCassetteCap", 1);
            _coinCassetteCap = configuration.GetValue<int>("MachineSetting:coinCassetteCap", 1);
            _minNoteValue = configuration.GetValue<int>("MachineSetting:minNoteValue", 20);
        }

        public class InventoryDiffResponse {
            public bool Success {get;set;} = false;
            public double CurrentInventory {get;set;} = 0;
            public double ExpectedInventory  {get;set;} = 0;
            public double Diff{get;set;} = 0;
        }

        public class StackerValidationResponse {
            public bool IsValid { get; set; }
            public string Message { get; set; } = string.Empty;
        }

        public class CassetteValidationDetail
        {
            public bool IsValid { get; set; }
            public int Inventory { get; set; }
            public int Capacity { get; set; }
        }

        public class CollectionValidationResponse
        {
            public CassetteValidationDetail Note { get; set; } = new CassetteValidationDetail();
            public CassetteValidationDetail Coin { get; set; } = new CassetteValidationDetail();
        }


        public async Task RefreshMachineInventory(){
            var CiInv = await CiInventory.GetCiInventory(_machineIP);

            // Ensure CiInv is not null and contains the expected structure
            if (CiInv != null && CiInv.TryGetValue("denominations", out var denominationsObj))
            {
                var denominations = (List<Dictionary<string, object>>)denominationsObj;

                foreach (var denomData in denominations)
                {
                    string fv = denomData["fv"].ToString() ?? "0";
                    int inStacker = denomData.ContainsKey("inStacker") ? Convert.ToInt32(denomData["inStacker"]) : 0;
                    int inCassette = denomData.ContainsKey("inCassette") ? Convert.ToInt32(denomData["inCassette"]) : 0;

                    // Find the matching inventory record by denomination
                    var inventory = await _context.Inventory.FirstOrDefaultAsync(i => i.Denom == fv);
                    if (inventory != null)
                    {
                        // Update the inStacker and inCassette fields
                        inventory.In_Stacker = inStacker;
                        inventory.In_Casset = inCassette;
                        inventory.InventoryQty = inStacker + inCassette;
                    }
                }

                // Save the updated inventory records to the database
                await _context.SaveChangesAsync();
            }
        }

        public async Task<InventoryDiffResponse> CalculateInventoryDiff(){
            try{
                if (_isWithMachine)
                {
                    await RefreshMachineInventory();
                }

                var inventories = await _context.Inventory.ToListAsync();
                double actualInventory = CalculationUtils.CalculateCashAmount(inventories);
                double expectedInventory = 0;
                double diff = 0;

                // Fetch the latest transaction in WIP status
                var latestWIP = await _context.MachineRequests
                    .Where(wip=>wip.Status == "Finished" && !wip.ReqID.StartsWith("RST"))
                    .OrderByDescending(wip => wip.DateTimeReq)
                    .FirstOrDefaultAsync();
                    
                if (latestWIP != null)
                {
                    // Retrieve the starting inventory amount
                    double invBefore = latestWIP.InvBefore.HasValue ? latestWIP.InvBefore.Value : 0;

                    var denomAmount = CalculationUtils.CalculateWipDenom(latestWIP);
                        
                    if (denomAmount == null){
                        throw new Exception("Error when calculate denomination amount");
                    }

                    // Calculate the expected inventory and the diff
                    expectedInventory = invBefore + denomAmount.Value;
                    diff = actualInventory - expectedInventory;
                }
                else
                {
                    // If no WIP exists, assume expected inventory equals actual inventory
                    expectedInventory = actualInventory;
                    diff = 0;
                }

                // Return the calculated inventory differences
                return new InventoryDiffResponse
                {
                    Success = true,
                    CurrentInventory = actualInventory,
                    ExpectedInventory = expectedInventory,
                    Diff = diff
                };

            }catch(Exception ex){
                Console.WriteLine($"Error calculating inventory difference: {ex.Message}");
                return new InventoryDiffResponse
                {
                    Success = false,
                    CurrentInventory = 0,
                    ExpectedInventory = 0,
                    Diff = 0
                };
            }
        }

        public async Task<StackerValidationResponse> ValidateStacker(bool refreshInv = false){
            try{
                if (_isWithMachine && refreshInv)
                {
                    await RefreshMachineInventory();
                }

                // Check if any inventory rows exist where Stacker_Min > 0 and In_Stacker is less than or equal to Stacker_Min
                bool existsLowInv = await _context.Inventory
                    .AnyAsync(inv => inv.Stacker_Min > 0 && inv.In_Stacker <= inv.Stacker_Min);

                return new StackerValidationResponse
                {
                    IsValid = !existsLowInv, // Returns true if no low inventory rows exist
                    Message = existsLowInv ? "Some stackers are below the minimum threshold." : "All stackers are above the minimum threshold."
                };


            }catch(Exception ex){
                Console.WriteLine($"Error checking stacker minimum: {ex.Message}");
                return new StackerValidationResponse
                {
                    IsValid = false,
                    Message = $"Error: {ex.Message}"
                };
            }
        }

        public async Task<CollectionValidationResponse> ValidateCassette(bool refreshInv = false){
            try{
                if (_isWithMachine && refreshInv)
                {
                    await RefreshMachineInventory();
                }

                // Fetch inventory data
                var inventories = await _context.Inventory.ToListAsync();

                // Aggregate notes and coins separately
                int totalNotes = inventories
                    .Where(inv => inv.Denom != null && inv.Value >= _minNoteValue)
                    .Sum(inv => inv.In_Casset);

                int totalCoins = inventories
                    .Where(inv => inv.Denom != null && inv.Value < _minNoteValue)
                    .Sum(inv => inv.In_Casset);

                // Compare with cassette capacities
                bool isValidNote = totalNotes < _noteCassetteCap;
                bool isValidCoin = totalCoins < _coinCassetteCap;

                return new CollectionValidationResponse
                {
                    Note = new CassetteValidationDetail
                    {
                        IsValid = totalNotes < _noteCassetteCap,
                        Inventory = totalNotes,
                        Capacity = _noteCassetteCap
                    },
                    Coin = new CassetteValidationDetail
                    {
                        IsValid = totalCoins < _coinCassetteCap,
                        Inventory = totalCoins,
                        Capacity = _coinCassetteCap
                    }
                };


            }catch(Exception ex){
                Console.WriteLine($"Error checking cassette capacity: {ex.Message}");
                return new CollectionValidationResponse
                {
                    Note = new CassetteValidationDetail
                    {
                        IsValid = false,
                        Inventory = 0,
                        Capacity = _noteCassetteCap
                    },
                    Coin = new CassetteValidationDetail
                    {
                        IsValid = false,
                        Inventory = 0,
                        Capacity = _coinCassetteCap
                    }
                };
            }
        }
    }
}
