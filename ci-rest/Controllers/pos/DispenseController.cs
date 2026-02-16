using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyApi.Model;
using MyApi.DTO;
using MyApi.Utils;

using System.Text.Json;

namespace MyApi.Controllers
{
     public class PosDispenseController : AbstractPosController
    {

        public PosDispenseController(ApplicationDbContext context,IConfiguration configuration) : base(context,configuration)
        {}


        // Endpoint: POST /api/pos/dispense
        [HttpPost("dispense")]
        public async Task<IActionResult> CreateDispense([FromBody] PosCreateDispenseDTO? request ){

            if (request == null)
            {
                return BadRequest(new { success = false, error = "Request body is missing" });
            }

            if (!ModelState.IsValid)
            {
                return BadRequest(new { success = false, error = "Missing required values" });
            }

            if (request.Amount <= 0){
                return BadRequest(new {success=false, error = "Amount must more than 0"});
            }

            var txPrefix = _transPrefix["DISPENSE"].Prefix;
            var txPrintType = _transPrefix["DISPENSE"].PrintType;
            var txReqId = $"{txPrefix}_{request.ReqId}";

            // Start a new transaction
            using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                // START: New Validation with inventory diff validation
                var WipError = await _wipUtil.ValidateExistsWIP(request.ReqId);

                if (WipError != null){
                    return WipError;
                }

                var InvChk = await _invUtil.CalculateInventoryDiff();

                if (!InvChk.Success){
                    return StatusCode(500, new { success = false, error = "Something went wrong at server side" });
                }

                if (InvChk.Diff != 0){
                    return Conflict(new {success = false, error = "Machine 'Cash Inventory' error." });
                }

                var totalCashBefore = InvChk.CurrentInventory;
                // END: New Validation with inventory diff validation

                // Get RecycleModules inventory using In_Stacker for dispensing calculations
                var recycleModulesInventory = await _context.Inventory.ToDictionaryAsync(i => i.Denom, i => i.In_Stacker);

                var remainAmount = request.Amount;
                var denominations = request.Denominations; // possible null or array of DenominationDTO;

                if (denominations != null && denominations.Any())
                {
                    // If denomination is not null -> check if their totalAmount equals to remainAmount?
                    var totalDenominationAmount = denominations.Sum(d => Convert.ToDouble(d.Denom) * d.Qty);

                    if (totalDenominationAmount != remainAmount)
                    {
                        return BadRequest(new { success = false, error = "Conflict between Amount and Denominations" });
                    }

                    // Check if RecycleModules inventory can dispense these denominations
                    foreach (var denomination in denominations)
                    {
                        if (denomination.Qty <= 0){
                            return BadRequest(new { success = false, error = $"Incorrect qty for ${denomination.Denom} : ${denomination.Qty}" });
                        }

                        if (!recycleModulesInventory.ContainsKey(denomination.Denom) || 
                            recycleModulesInventory[denomination.Denom] < denomination.Qty)
                        {
                            return Conflict(new { success = false, error = $"Not enough cash to dispense : {denomination.Denom}" });
                        }
                    }
                }
                else
                {
                    // If denomination is null -> calculate denominations from remainAmount and RecycleModules inventory
                    denominations = CalculateDenominations(remainAmount, recycleModulesInventory);

                    if (denominations == null || !denominations.Any())
                    {
                        return Conflict(new { success = false, error = "Not enough cash to dispense" });
                    }
                }

                // Convert denominations to the expected JSON format for storage and messaging
                var denominationList = denominations.Select(d => new { denom = d.Denom, qty = d.Qty }).ToList();
                var denominationJson = JsonSerializer.Serialize(denominationList);

                // Assigning values to newDispense
                var newDispense = new MachineRequest
                {
                    ReqID =  txReqId,
                    ClientReqID = request.ReqId,
                    POSID = request.PosId,
                    MachineID = request.MachineId,
                    Amount = request.Amount,
                    Request = txPrintType,
                    DateTimeReq = DateTime.Now,
                    Cancel_Request = false,
                    // Denom = denominationJson, // Replace with JSON string of Expected
                    Status = "WIP",
                    PrintReceipt = request.PrintReceipt != false,
                    InvBefore = totalCashBefore
                };

                _context.MachineRequests.Add(newDispense);
                await _context.SaveChangesAsync();

                // Send a message to another service
                if (_isWithMachine){
                    _mathService.SendMessage("ID("+newDispense.ID+")");
                    var messageToSend = "CashOut("+denominationJson+")"; // JSON sgting of expected
                    _mathService.SendMessage(messageToSend);
                }

                await transaction.CommitAsync();

                return Ok(new { success = true,
                    message = "Dispense created successfully", 
                    wipId = newDispense.ID, 
                    // data = JsonUtils.ConvertMachineRequestToJson(newDispense) 
                    data = newDispense 
                });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                // Log the error message to the console
                Console.WriteLine($"An error occurred: {ex.Message}");
                Console.WriteLine($"Stack Trace: {ex.StackTrace}");
                return StatusCode(500, new { success = false, error = "Something went wrong at server side" });
            }
        }

        // Endpoint: GET /api/pos/dispense/{id}
        [HttpGet("dispense/{id}")]
        public async Task<IActionResult> GetDispenseById(int id)
        {
            try
            {
                var dispense = await _context.MachineRequests.FirstOrDefaultAsync(mr => mr.ID == id);

                if (dispense == null)
                {
                    return NotFound(new { success = false, error = "Incorrect ID" });
                }

                return Ok(new
                {
                    success = true,
                    data = JsonUtils.ConvertMachineRequestToJson(dispense)
                });
            }
            catch (Exception)
            {
                return StatusCode(500, new { success = false, error = "Something went wrong at server side" });
            }
        }
    }
}
