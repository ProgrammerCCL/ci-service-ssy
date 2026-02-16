using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;
using MyApi.Model;
using MyApi.Utils;
using Newtonsoft.Json;
using MyApi.DTO;
using System.Text.Json;

namespace MyApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class InventoryController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly string? _machineIP = null;
        private readonly bool _isWithMachine = false;

        private readonly int _noteCassetteCap;
        private readonly int _coinCassetteCap;

        private readonly int _minNoteValue = 20;


        public InventoryController(ApplicationDbContext context,IConfiguration configuration)
        {
            try{
                _context = context;
                _isWithMachine = configuration.GetValue<bool>("MachineSetting:withMachine") == true;
                _machineIP = configuration.GetValue<string>("MachineSetting:machineIp");
                _noteCassetteCap = configuration.GetValue<int?>("MachineSetting:noteCassetteCap") ?? 300;
                _coinCassetteCap = configuration.GetValue<int?>("MachineSetting:coinCassetteCap") ?? 500;
            }catch(Exception ex)
            {
                // Log the error message to the console
                Console.WriteLine($"An error occurred: {ex.Message}");
                Console.WriteLine($"Stack Trace: {ex.StackTrace}");
            }
        }

        private async Task RefreshMachineInventory(){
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

        // GET: api/inventory
        [HttpGet]
        public async Task<IActionResult> GetAllInventory()
        {
            if (_isWithMachine){
                await RefreshMachineInventory();
            }

            try
            {
                var inventoryList = await _context.Inventory.ToListAsync();

                // Calculate actNoteCassette and actCoinCassette
                var actNoteCassette = inventoryList
                    .Where(i => i.Value >= _minNoteValue) // Assume _minNoteValue is defined
                    .Sum(i => i.In_Casset);

                var actCoinCassette = inventoryList
                    .Where(i => i.Value < _minNoteValue) // Assume _minNoteValue is defined
                    .Sum(i => i.In_Casset);

                var messages = new List<string>();

                if (actNoteCassette >= 0.9 * _noteCassetteCap)
                    messages.Add("NOTE: Cassette > 90%");

                if (actCoinCassette >= 0.9 * _coinCassetteCap)
                    messages.Add("COIN: Cassette > 90%");
                    
                if (actNoteCassette >= _noteCassetteCap)
                    messages.Add("NOTE: Cassette = 100%");

                if (actCoinCassette >= _coinCassetteCap)
                    messages.Add("COIN: Cassette = 100%");

                var message = string.Join(", ", messages);

                return Ok(new { success = true, data = inventoryList, message });
            }
            catch (Exception)
            {
                return StatusCode(500, new { success = false, error = "Something went wrong at server side" });
            }
        }

        // GET: api/inventory/{denom}
        [HttpGet("{denom}")]
        public async Task<IActionResult> GetInventoryByDenom(string denom)
        {
            try
            {
                var inventoryItem = await _context.Inventory.FirstOrDefaultAsync(i => i.Denom == denom);
                if (inventoryItem == null)
                {
                    return NotFound(new { success = false, error = "Denomination not found" });
                }

                return Ok(new { success = true, data = inventoryItem });
            }
            catch (Exception)
            {
                return StatusCode(500, new { success = false, error = "Something went wrong at server side" });
            }
        }
    
        [HttpPatch()]
        public async Task<IActionResult> PatchInventoryData([FromBody] PatchInvDTO? request){
            if (request == null)
            {
                return BadRequest(new { success = false, error = "Request body is missing" });
            }

            if (request.Denominations == null || request.Denominations.Length == 0)
            {
                return BadRequest(new { success = false,reqId=request.ReqId, error = "Missing required values" });
            }

            try
            {
                // Process each denomination in the request
                foreach (var denom in request.Denominations)
                {
                    // Retrieve the existing inventory record based on the Denom value
                    var inventoryRecord = await _context.Inventory.FirstOrDefaultAsync(i => i.Denom == denom.Denom);

                    if (inventoryRecord != null)
                    {
                        // Update fields if provided in the request
                        if (denom.StackerMin.HasValue)
                        {
                            inventoryRecord.Stacker_Min = denom.StackerMin.Value;
                        }

                        if (denom.RefillPoint.HasValue)
                        {
                            inventoryRecord.Refill_Point = denom.RefillPoint.Value;
                        }
                    }
                }

                // Save the updates to the database
                await _context.SaveChangesAsync();

                // Return success response
                return Ok(new { success = true, reqId=request.ReqId, message = "Inventory updated successfully" });
            }
            catch (Exception ex)
            {
                // Log exception and return error
                Console.WriteLine($"[ERROR] {ex.Message}");
                return StatusCode(500, new { success = false, error = "An error occurred while updating the inventory" });
            }
        }
    
        // GET: api/inventory/diff
        [HttpGet("diff")]
        public async Task<IActionResult> GetInventoryDiff(){
            try{
                if (_isWithMachine){
                    await RefreshMachineInventory();
                }

                var inventories = await _context.Inventory.ToListAsync();
                double actualInventory = CalculationUtils.CalculateCashAmount(inventories);
                double expectedInventory = 0;
                double diff = 0;

                // Fetch the latest transaction in WIP status
                var latestWIP = await _context.MachineRequests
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

                    // Calculate the diff
                    expectedInventory = invBefore + denomAmount.Value;
                    diff = actualInventory - expectedInventory;
                }

                string adjustment;
                if (diff == 0)
                {
                    adjustment = "none";
                }
                else if (diff > 0)
                {
                    adjustment = "refundTo:customer";
                }
                else if (diff < 0)
                {
                    adjustment = "refundTo:machine";
                }
                else
                {
                    adjustment = "investigate";
                }


                return Ok(new {success = true,
                    actualInventory,
                    expectedInventory,
                    diff,
                    adjustment,
                    details = new {inventories, latestWIP}  });
            }catch (Exception ex)
            {   
                Console.WriteLine($"[ERROR] {ex.Message}");
                return StatusCode(500, new { success = false, error = "Something went wrong at server side" });
            }
        }
    }
}
