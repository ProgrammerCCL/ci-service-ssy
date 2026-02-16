using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyApi.Model;
using MyApi.DTO;
using MyApi.Utils;

namespace MyApi.Controllers
{
     public class PosRefillController : AbstractPosController
    {

        public PosRefillController(ApplicationDbContext context,IConfiguration configuration) : base(context,configuration)
        {}

        [HttpPost("refill")]
        public async Task<IActionResult> CreateRefill([FromBody] PosCreateRefillDTO? request)
        {
            if (request == null)
            {
                return BadRequest(new { success = false, error = "Request body is missing" });
            }

            if (!ModelState.IsValid)
            {
                return BadRequest(new { success = false, error = "Missing required values" });
            }

            var trxPrefix = _transPrefix["REFILL"].Prefix;
            var trxPrintType = _transPrefix["REFILL"].PrintType;
            var trxReqId = $"{trxPrefix}_{request.ReqId}";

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

                var newRefill = new MachineRequest
                {
                    ReqID = trxReqId,
                    ClientReqID = request.ReqId,
                    POSID = request.PosId,
                    MachineID = request.MachineId,
                    Request = trxPrintType,
                    DateTimeReq = DateTime.Now,
                    Cancel_Request = false,
                    Status = "WIP",
                    PrintReceipt = request.PrintReceipt != false,
                    InvBefore = totalCashBefore
                };

                _context.MachineRequests.Add(newRefill);
                await _context.SaveChangesAsync();

                // Send a message to another service
                if (_isWithMachine){
                    _mathService.SendMessage("ID(" + newRefill.ID + ")");
                    var messageToSend = "Replenis";
                    _mathService.SendMessage(messageToSend);
                }

                await transaction.CommitAsync();

                return StatusCode(201,new { 
                    success = true, 
                    message = "Refill created successfully", 
                    wipId = newRefill.ID, 
                    // data = JsonUtils.ConvertMachineRequestToJson(newRefill) 
                    data = newRefill 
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

        // Endpoint: GET /api/pos/refill/{id}
        [HttpGet("refill/{id}")]
        public async Task<IActionResult> GetRefillById(int id)
        {
            try
            {
                var refill = await _context.MachineRequests.FirstOrDefaultAsync(mr => mr.ID == id);

                if (refill == null)
                {
                    return NotFound(new { success = false, error = "Incorrect ID" });
                }

                return Ok(new
                {
                    success = true,
                    data = JsonUtils.ConvertMachineRequestToJson(refill)
                });
            }
            catch (Exception)
            {
                return StatusCode(500, new { success = false, error = "Something went wrong at server side" });
            }
        }

        [HttpPatch("refill/{id}/end")]
        public async Task<IActionResult> EndRefill(int id){
            var trxPrefix = _transPrefix["REFILL"].Prefix;

            try
            {
                var refill = await _context.MachineRequests.FirstOrDefaultAsync(mr => mr.ID == id);

                if (refill == null || refill.ReqID == null)
                {
                    return NotFound(new { success = false, error = "Incorrect ID" });
                }

                var reqIdSplited = refill.ReqID.Split("_");
                if (reqIdSplited[0] != trxPrefix || refill.Status != "WIP"){
                    return BadRequest(new{success = false, error = "Incorrect transaction."});
                }

                if (_isWithMachine){
                    _mathService.SendMessage("Replenis_End");
                }

                return Ok(new
                {
                    success = true,
                    message = "Refill ended", 
                    data = JsonUtils.ConvertMachineRequestToJson(refill)
                });
            }
            catch (Exception)
            {
                return StatusCode(500, new { success = false, error = "Something went wrong at server side" });
            }


        }
    }
}