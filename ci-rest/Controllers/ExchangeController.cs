using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;
using MyApi.Model;
using MyApi.DTO;
using MyApi.Utils;


using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Culculation;

namespace MyApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ExchangeController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly Dictionary<string, TransPrefixEntry> _transPrefix;

        private const double _MIN_INV = 999;

        private readonly bool _isWithMachine;

        private readonly Class1 _mathService;

        private readonly ValidationUtils _wipUtil;
        private readonly InventoryUtils _invUtil;

        public ExchangeController(ApplicationDbContext context,IConfiguration configuration)
        {
            try{
            _context = context;
            
            _isWithMachine = configuration.GetValue<bool>("MachineSetting:withMachine") == true;
            
            _transPrefix = configuration.GetSection("TransPrefix").Get<Dictionary<string, TransPrefixEntry>>()
                      ?? throw new ArgumentNullException(nameof(configuration));

            _wipUtil = new ValidationUtils(context);
            _invUtil = new InventoryUtils(context,configuration);
            
            if (_isWithMachine)
            {
                _mathService = new Class1();
            }
            }catch(Exception ex)
            {
                // Log the error message to the console
                Console.WriteLine($"An error occurred: {ex.Message}");
                Console.WriteLine($"Stack Trace: {ex.StackTrace}");
            }
        }

        // Endpoint: POST /api/exchange/sale
        [HttpPost("sale")]
        public async Task<IActionResult> CreateExchangeSale([FromBody] CreateExchangeDTO? request)
        {
            if (request == null)
            {
                return BadRequest(new { success = false, error = "Request body is missing" });
            }

            if (!ModelState.IsValid)
            {
                return BadRequest(new { success = false, error = "Missing required values" });
            }

            if (request.Amount <= 0){
                return BadRequest(new {success = false, error = "Amount must more than 0"});
            }

            var txPrefix = _transPrefix["EXCHANGE_SALE"].Prefix;
            var txPrintType = _transPrefix["EXCHANGE_SALE"].PrintType;
            var txReqId = $"{txPrefix}_{request.ReqId}_0";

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

                // Validate minimum stacker
                var stackerValid = await _invUtil.ValidateStacker();
                if (!stackerValid.IsValid){
                    return Conflict(new {success = false, error = "Low 'Cash in stacker' error."});
                }

                // Validate cassette capacity
                var collectionValid = await _invUtil.ValidateCassette();
                if (!collectionValid.Note.IsValid || !collectionValid.Coin.IsValid){
                    return Conflict(new {success = false, error = "Full 'Cash in collection' error."});
                }

                 // Get the inventory in the stacker
                var stackerInventory = await _context.Inventory
                    .Where(inv => inv.In_Stacker > 0)
                    .OrderByDescending(inv => inv.Value)
                    .ToListAsync();

                // Step 1: Check if there's enough inventory for the minimum change (999)
                var remainingChangeAmount = CalculationUtils.CalculateDispenseRemain(_MIN_INV,stackerInventory);

                // If after the loop there's still some remaining amount, it means we can't dispense the full amount
                if (remainingChangeAmount > 0)
                {
                    return Conflict(new { success = false, error = "Low cash error. Not enough inventory to dispense change." });
                }

                // Disable this step for sale.
                // Step 2: Check if there's enough inventory for the user's selected denominations and quantities
                foreach (var selectedDenom in request.Denominations)
                {
                    var denomInventory = stackerInventory.FirstOrDefault(inv => inv.Denom == selectedDenom.Denom);
                    if (denomInventory == null)
                    {
                        return Conflict(new { success = false, error = $"Denomination {selectedDenom.Denom} is not available in the machine." });
                    }

                    if (denomInventory.In_Stacker < selectedDenom.Qty)
                    {
                        return Conflict(new { success = false, error = $"Insufficient quantity for denomination {selectedDenom.Denom}. Available: {denomInventory.In_Stacker}, Requested: {selectedDenom.Qty}" });
                    }
                }

                // Explicitly assigning values to newSale
                var newSale = new MachineRequest
                {
                    ReqID = txReqId,
                    ClientReqID = request.ReqId,
                    POSID = request.PosId,
                    MachineID = request.MachineId,
                    Amount = request.Amount,
                    Request = txPrintType,
                    DateTimeReq = DateTime.Now,
                    Cancel_Request = false,
                    Status = "WIP",
                    PrintReceipt = request.PrintReceipt != false,
                    InvBefore = totalCashBefore
                };

                _context.MachineRequests.Add(newSale);
                await _context.SaveChangesAsync();

                // Send a message to another service if the request is a sale
                if (_isWithMachine){
                    _mathService.SendMessage("ID(" + newSale.ID + ")");
                    var messageToSend = "sale(" + newSale.Amount.ToString() + ")";
                    _mathService.SendMessage(messageToSend);
                }

                await transaction.CommitAsync();

                return StatusCode(201,new { 
                    success = true, 
                    message = "Exchange (Sale) created successfully", 
                    wipId = newSale.ID, 
                    // data = JsonUtils.ConvertMachineRequestToJson(newSale) 
                    data = newSale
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


        // Endpoint: POST /api/exchange/dispense
        [HttpPost("dispense")]
        public async Task<IActionResult> CreateExchangeDispense([FromBody] CreateExchangeDTO? request)
        {
            if (request == null)
            {
                return BadRequest(new { success = false, error = "Request body is missing" });
            }

            if (!ModelState.IsValid)
            {
                return BadRequest(new { success = false, error = "Missing required values" });
            }

            if (request.Amount <= 0){
                return BadRequest(new {success = false, error = "Amount must more than 0"});
            }

            var txPrefix = _transPrefix["EXCHANGE_DISPENSE"].Prefix;
            var txPrintType = _transPrefix["EXCHANGE_DISPENSE"].PrintType;
            var txReqId = $"{txPrefix}_{request.ReqId}_1";
            var txPreReq = $"{txPrefix}_{request.ReqId}_0";

            // Start a new transaction
            using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                var dispSale = await _context.MachineRequests.FirstOrDefaultAsync(
                    wip => wip.ReqID == txPreReq && wip.Status == "Finished"
                );

                var InvChk = await _invUtil.CalculateInventoryDiff();

                if (!InvChk.Success){
                    return StatusCode(500, new { success = false, error = "Something went wrong at server side" });
                }

                if (InvChk.Diff != 0){
                    return Conflict(new {success = false, error = "Machine 'Cash Inventory' error." });
                }

                var totalCashBefore = InvChk.CurrentInventory;
                // END: New Validation with inventory diff validation

                 // Get the inventory in the stacker
                var stackerInventory = await _context.Inventory
                    .Where(inv => inv.In_Stacker > 0)
                    .OrderByDescending(inv => inv.Value)
                    .ToListAsync();

                // Setp 1: We no need to validate minimum change in this function. just dispense only required amount.

                // Step 2: Check if there's enough inventory for the user's selected denominations and quantities
                foreach (var selectedDenom in request.Denominations)
                {
                    var denomInventory = stackerInventory.FirstOrDefault(inv => inv.Denom == selectedDenom.Denom);
                    if (denomInventory == null)
                    {
                        return Conflict(new { success = false, error = $"Denomination {selectedDenom.Denom} is not available in the machine." });
                    }

                    if (denomInventory.In_Stacker < selectedDenom.Qty)
                    {
                        return Conflict(new { success = false, error = $"Insufficient quantity for denomination {selectedDenom.Denom}. Available: {denomInventory.In_Stacker}, Requested: {selectedDenom.Qty}" });
                    }
                }

                var denominations = request.Denominations; // possible null or array of DenominationDTO;

                // Convert denominations to the expected JSON format for storage and messaging
                var denominationList = denominations.Select(d => new { denom = d.Denom, qty = d.Qty }).ToList();
                var denominationJson = System.Text.Json.JsonSerializer.Serialize(denominationList);
                var calculatedAmount = request.Denominations.Sum(denom => Convert.ToDouble(denom.Denom) * denom.Qty);

                // Explicitly assigning values to newDispense
                var newDispense = new MachineRequest
                {
                    ReqID = txReqId,
                    ClientReqID = request.ReqId,
                    POSID = request.PosId,
                    MachineID = request.MachineId,
                    Amount = calculatedAmount,
                    Request = txPrintType,
                    DateTimeReq = DateTime.Now,
                    Cancel_Request = false,
                    Status = "WIP",
                    PrintReceipt = request.PrintReceipt != false,
                    InvBefore = totalCashBefore
                };

                _context.MachineRequests.Add(newDispense);
                await _context.SaveChangesAsync();

                Console.WriteLine("[DEBUG]");
                Console.WriteLine(denominationJson);

                // Send a message to another service
                if (_isWithMachine){
                    Console.WriteLine("Send message to SOAP : START");
                    _mathService.SendMessage("ID(" + newDispense.ID + ")");
                    var messageToSend = "CashOut("+denominationJson+")"; // JSON sgting of expected
                    _mathService.SendMessage(messageToSend);
                    Console.WriteLine("Send message to SOAP : END");
                }

                await transaction.CommitAsync();

                return StatusCode(201,new { 
                    success = true, 
                    message = "Exchange (Dispense) created successfully", 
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
    }
}