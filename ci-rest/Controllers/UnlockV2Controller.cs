using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyApi.Model;
using MyApi.DTO;
using MyApi.Utils;

using Culculation; // Class1 ?

namespace MyApi.Controllers
{
    [ApiController]
    [Route("api/v2/remove-cassette")]
    public class UnlockV2Controller : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        private readonly Dictionary<string, TransPrefixEntry> _transPrefix;

        private readonly bool _isWithMachine;

        private readonly Class1 _mathService;

        private readonly ValidationUtils _wipUtil;
        private readonly InventoryUtils _invUtil;

        private readonly string[] MC_IDLE_FINISH = {
            "StatusChange STATUS_IDLE",
            "Empty COFB","Empty COFC",
            "CassetteInserted 20069703"
            };

        /// <summary>
        /// Initializes a new instance of the <see cref="UnlockV2Controller"/> class.
        /// </summary>
        /// <param name="context">The application database context.</param>
        /// <param name="configuration">The application configuration.</param>
        public UnlockV2Controller(ApplicationDbContext context, IConfiguration configuration)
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

        // Endpoint: POST /api/v2/remove-cassette
        [HttpPost()]
        public async Task<IActionResult> CreateUnlocCassette([FromBody] CreateUnlockCassetteDTO? request)
        {
            if (request == null)
            {
                return BadRequest(new { success = false, error = "Request body is missing" });
            }

            if (!ModelState.IsValid)
            {
                return BadRequest(new { success = false, error = "Invalid data.", details = ModelState });
            }

            var txPrefix = _transPrefix["RELEASE"].Prefix;
            var txPrintType = _transPrefix["RELEASE"].PrintType;
            var txReqId = $"{txPrefix}_{request.ReqId}";

            using var transaction = await _context.Database.BeginTransactionAsync();

            try{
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

                // Explicitly assigning values to newEndOfDay
                var newEndOfDay = new MachineRequest
                {
                    ReqID = txReqId,
                    ClientReqID = request.ReqId,
                    POSID = request.PosId,
                    MachineID = request.MachineId,
                    Request = txPrintType,
                    DateTimeReq = DateTime.Now,
                    Cancel_Request = false,
                    Status = "WIP",
                    InvBefore = totalCashBefore,
                    PrintReceipt=request.PrintReceipt == true
                };

                _context.MachineRequests.Add(newEndOfDay);
                await _context.SaveChangesAsync();
               
                // Send a message to another service if the request is a sale
                if (_isWithMachine){
                    _mathService.SendMessage("ID(" + newEndOfDay.ID + ")");
                    
                    var messageToSend = $"Collect([])";
                    _mathService.SendMessage(messageToSend);
                }

                await transaction.CommitAsync();

                return StatusCode(201,new { 
                    success = true, 
                    message = "Unlock cassette process started", 
                    wipId = newEndOfDay.ID, 
                    data = newEndOfDay ,
                    PrintReceipt = request.PrintReceipt == true
                });

            }catch (Exception ex)
            {

                await transaction.RollbackAsync();

                // Log the error message to the console
                Console.WriteLine($"An error occurred: {ex.Message}");
                Console.WriteLine($"Stack Trace: {ex.StackTrace}");

                return StatusCode(500, new { success = false, error = "An internal server error occurred." });
            }
        }

        // Endpoint PATCH /api/v2/remove-cassette/{id}/remove?mc=note
        [HttpPatch("{id}/remove")]
        public async Task<IActionResult> RemoveCassette(string id,[FromQuery] string? mc){
            try
            {
                if (mc?.ToLower() != "note" && mc?.ToLower() != "coin"){
                    return BadRequest(new { success = false, error = "Bad request" });
                }
                // var unlockUnit = mc == "note" ? 1 : 2;

                // Query MachineRequests where Status is WIP
                var wips = await _context.MachineRequests.FirstOrDefaultAsync(wip => wip.ID == int.Parse(id));
                
                // if wips exists
                // if wips.status is WIP
                // if wips.request is "endofday"
                var validateWip = CollectMoneyUtils.ValidateWipRequest(wips);
                if (!validateWip.IsValid){
                    return BadRequest(new {success=false, error=validateWip.ErrorMessage});
                }

                // Send a message to another service if the request is a sale
                if (_isWithMachine){
                    var messageToSend = $"Unlock{mc}"; // "Unlocknote" | "Unlockcoin"
                    _mathService.SendMessage(messageToSend);
                }

                return Ok(new
                {
                    success = true,
                    message = $"Removing {mc} cassette"
                });
            }
            catch (Exception ex)
            {
                // Log the error message to the console
                Console.WriteLine($"An error occurred: {ex.Message}");
                Console.WriteLine($"Stack Trace: {ex.StackTrace}");
                return StatusCode(500, new { success = false, error = "An internal server error occurred." });
            }
        }

        // Endpoint PATCH /api/v2/remove-cassette/{id}/finish
        [HttpPatch("{id}/finish")]
        public async Task<IActionResult> FinishCollectCassette(string id){
            try
            {
                // Query MachineRequests where Status is WIP
                var wips = await _context.MachineRequests.FirstOrDefaultAsync(wip => wip.ID == int.Parse(id));
                
                // if wips exists
                // if wips.status is WIP
                // if wips.request is "endofday"
                var validateWip = CollectMoneyUtils.ValidateWipRequest(wips);
                if (!validateWip.IsValid){
                    return BadRequest(new {success=false, error=validateWip.ErrorMessage});
                }

                if (wips == null || !MC_IDLE_FINISH.Contains(wips.StatusNote) || !MC_IDLE_FINISH.Contains(wips.StatusCoin)){
                    return BadRequest(new { success = false, error = $"Machine is NOT ready to finish." });
                }

                // Send a message to another service if the request is a sale
                if (_isWithMachine){
                    var messageToSend = $"Finish"; // "Finish"
                    _mathService.SendMessage(messageToSend);
                }

                return Ok(new
                {
                    success = true,
                    message = $"Finishing Remove Cassette process."
                });
            }
            catch (Exception ex)
            {
                // Log the error message to the console
                Console.WriteLine($"An error occurred: {ex.Message}");
                Console.WriteLine($"Stack Trace: {ex.StackTrace}");
                return StatusCode(500, new { success = false, error = "An internal server error occurred." });
            }
        }

    }

}