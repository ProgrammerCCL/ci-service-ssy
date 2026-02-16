using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyApi.Model;
using MyApi.DTO;
using MyApi.Utils;

namespace MyApi.Controllers
{
     public class PosSaleController : AbstractPosController
    {
        protected readonly double _MIN_INV = 999;

        public PosSaleController(ApplicationDbContext context,IConfiguration configuration) : base(context,configuration)
        {}


        // Endpoint: POST /api/pos/sale
        [HttpPost("sale")]
        public async Task<IActionResult> CreateSale([FromBody] PosCreateSaleDTO? request)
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
                return BadRequest(new {success=false, error = "Amount must more than 0"});
            }

            var txPrefix = _transPrefix["SALE"].Prefix;
            var txPrintType = _transPrefix["SALE"].PrintType;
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

                // Validate minimum stacker
                var stackerValid = await _invUtil.ValidateStacker();
                if (!stackerValid.IsValid){
                    return Conflict(new {success=false, error = "Low 'Cash in stacker' error."});
                }

                // Validate cassette capacity
                var collectionValid = await _invUtil.ValidateCassette();
                if (!collectionValid.Note.IsValid || !collectionValid.Coin.IsValid){
                    return Conflict(new {success=false, error = "Full 'Cash in collection' error."});
                }

                // Validate Minimum change capability
                var stackerInventory = await _context.Inventory
                    .Where(inv => inv.In_Stacker > 0)
                    .OrderByDescending(inv => inv.Value)
                    .ToListAsync();
                
                var remainingAmount = CalculationUtils.CalculateDispenseRemain(_MIN_INV,stackerInventory);

                // If after the loop there's still some remaining amount, it means we can't dispense the full amount
                if (remainingAmount > 0)
                {
                    return Conflict(new { success = false, error = "Low cash error. Not enough inventory to dispense change." });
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
                    message = "Sale created successfully", 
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

        // Endpoint: GET /api/pos/sale/{id}
        [HttpGet("sale/{id}")]
        public async Task<IActionResult> GetSale(int id)
        {
            try
            {
                var sale = await _context.MachineRequests.FirstOrDefaultAsync(mr => mr.ID == id);

                if (sale == null)
                {
                    return NotFound(new { success = false, error = "Incorrect ID" });
                }

                return Ok(new
                {
                    success = true,
                    data = JsonUtils.ConvertMachineRequestToJson(sale)
                });
            }
            catch (Exception)
            {
                return StatusCode(500, new { success = false, error = "Something went wrong at server side" });
            }
        }

    
        // Endpoint: PATCH /api/pos/sale/{id}
        [HttpPatch("sale/{id}")]
        public async Task<IActionResult> PatchCancelSale(int id, [FromBody] PosPatchCancelDTO request)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new { success = false, error = "Missing required values" });
            }
            
            var txPrefix = _transPrefix["SALE"].Prefix;
            var txReqId = $"{txPrefix}_{request.ReqId}";

            // Start a new transaction
            using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                // Check if a sale exists with the specified id, ReqId, and PosId
                var sale = await _context.MachineRequests.FirstOrDefaultAsync(mr =>
                    mr.ID == id && mr.Status == "WIP" && mr.ReqID == txReqId);

                double refundAmount = sale?.Cashin ?? 0;

                if (sale == null)
                {
                    return NotFound(new { success = false, error = "Transaction NOT found." });
                }else if (sale.Status != "WIP"){
                    return BadRequest(new { success = false, error = $"Transaction status is invalid : {sale.Status}" });
                }else if (refundAmount > 0){
                    
                    if (request.Force != true){  
                        // Allow to cancel sale only if cashIn == 0
                        return BadRequest(new { success = false, error = $"Transaction has received cash : {sale.Cashin}" });
                    }else{
                        // Force to cancel sale.

                        var stackerInventory = await _context.Inventory
                            .Where(inv => inv.In_Stacker > 0)
                            .OrderByDescending(inv => inv.Value)
                            .ToListAsync();

                        double remainAmount = CalculationUtils.CalculateDispenseRemain(refundAmount,stackerInventory);

                        // Check if cash inventory
                        if (remainAmount > 0){
                            return Conflict(new { success = false, error = "Not enough cash to refund." });
                        }
                    }
                }

                // Update the cancel request status
                sale.Cancel_Request = request.CancelRequest;
                await _context.SaveChangesAsync();

                if (_isWithMachine){
                    _mathService.SendMessage("cancelsale");
                }

                await transaction.CommitAsync();

                return Ok(new { 
                    success = true, 
                    message = "Sale cancellation started", 
                    data = JsonUtils.ConvertMachineRequestToJson(sale),
                    });
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                return StatusCode(500, new { success = false, error = "Something went wrong at server side" });
            }
        }
    }
}
