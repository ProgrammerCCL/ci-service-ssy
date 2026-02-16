using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyApi.Model;
using MyApi.DTO;
using MyApi.Utils;


using Culculation;

namespace MyApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class EndOfDayController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly Dictionary<string, TransPrefixEntry> _transPrefix;

        private readonly string[] MC_COLLECT_DENINE = {"StatusChange STATUS_ERROR"};
        private readonly string[] MC_IDLE_REMOVE = {
            "StatusChange STATUS_IDLE",
            "Full COFB", "Full COFC",
            "Empty COFB", "Empty COFC",
            "Full CONTAINER_C4A_COUNTER", // CI 10X
            "CassetteInserted 20069703", // CI 10X
            "WaitForInsertion COLLECTION_BOX"
            };
        private readonly string[] MC_IDLE_FINISH = {
            "StatusChange STATUS_IDLE",
            "Empty COFB","Empty COFC",
            "CassetteInserted 20069703"
            };

        private readonly bool _isWithMachine;

        private readonly Class1 _mathService;

        private readonly ValidationUtils _wipUtil;
        private readonly InventoryUtils _invUtil;

        public EndOfDayController(ApplicationDbContext context,IConfiguration configuration)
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

        // Endpoint: POST /api/endofday
        [HttpPost()]
        public async Task<IActionResult> CreateEndOfDay([FromBody] CreateEndOfDayDTO? request)
        {
            // Check if the request body is null
            if (request == null)
            {
                return BadRequest(new { success = false, error = "Request body is missing" });
            }

            // Check if ModelState is valid based on DTO validation
            if (!ModelState.IsValid)
            {
                return BadRequest(new { success = false, error = "Missing or invalid required values" });
            }

            var txPrefix = _transPrefix["RELEASE"].Prefix;
            var txPrintType = _transPrefix["RELEASE"].PrintType;
            var txReqId = $"{txPrefix}_{request.ReqId}";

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

                // Count the items in In_Stacker > 0
                var invCount = await _context.Inventory
                    .Where(i => i.In_Stacker > 0 || i.In_Casset > 0)
                    .CountAsync();

                if (invCount == 0)
                {
                    return BadRequest(new { success = false, error = "Zero inventory, End of Day process not allowed" });
                }

                // Validate and prepare denominations
                var validationResult = await CollectMoneyUtils.ValidateAndPrepareDenominationsAsync(_context, request.Denominations,true);

                // Check if validation failed
                if (!validationResult.IsValid)
                {
                    return BadRequest(new { success = false, error = validationResult.ErrorMessage });
                }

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
                    
                    var messageToSend = $"Collect({validationResult.DenominationJson})"; // "Collect([{\"denom\":1000,\"qty\":1},{\"denom\":500,\"qty\":1}])"
                    _mathService.SendMessage(messageToSend);

                    // if (validationResult.DenominationJson == "[]"){
                    //     _mathService.SendMessage("removeCassette");
                    // }
                }

                await transaction.CommitAsync();

                return StatusCode(201,new { 
                    success = true, 
                    message = "End of Day process started, collecting money", 
                    wipId = newEndOfDay.ID, 
                    // data = JsonUtils.ConvertMachineRequestToJson(newEndOfDay) 
                    data = newEndOfDay ,
                    PrintReceipt = request.PrintReceipt != false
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
    
        // Endpoint PATCH /api/endofday/{id}/collect
        [HttpPatch("{id}/collect")]
        public async Task<IActionResult> CollectCash(string id,[FromBody] CreateEndOfDayDTO? request){
            // Check if the request body is null
            if (request == null)
            {
                return BadRequest(new { success = false, error = "Request body is missing" });
            }

            // Check if ModelState is valid based on DTO validation
            if (!ModelState.IsValid)
            {
                return BadRequest(new { success = false, error = "Missing or invalid required values" });
            }

            try
            {
                // Query MachineRequests where Status is WIP
                var wips = await _context.MachineRequests.FirstOrDefaultAsync(wip => wip.ID == int.Parse(id));
                
                var validateWip = CollectMoneyUtils.ValidateWipRequest(wips);
                if (!validateWip.IsValid){
                    return BadRequest(new {success=false, error=validateWip.ErrorMessage});
                }

                if (wips == null || MC_COLLECT_DENINE.Contains(wips.StatusNote) || MC_COLLECT_DENINE.Contains(wips.StatusCoin)){
                    return BadRequest(new { success = false, error = $"Machine is NOT ready to collect money." });
                }

                // Validate and prepare denominations
                var validationResult = await CollectMoneyUtils.ValidateAndPrepareDenominationsAsync(_context, request.Denominations);

                // Check if validation failed
                if (!validationResult.IsValid)
                {
                    return BadRequest(new { success = false, error = validationResult.ErrorMessage });
                }

                // Send a message to another service if the request is valid
                if (_isWithMachine)
                {
                    var messageToSend = $"Collect({validationResult.DenominationJson})"; // "[{\"denom\":1000,\"qty\":1},{\"denom\":500,\"qty\":1}]"
                    _mathService.SendMessage(messageToSend);
                }

                return Ok(new
                {
                    success = true,
                    message = "Collect money process is started"
                });
            }
            catch (Exception ex)
            {
                // Log the error message to the console
                Console.WriteLine($"An error occurred: {ex.Message}");
                Console.WriteLine($"Stack Trace: {ex.StackTrace}");
                return StatusCode(500, new { success = false, error = "Something went wrong at server side" });
            }
        }

        // Endpoint PATCH /api/endofday/{id}/remove?mc=note&force=true
        [HttpPatch("{id}/remove")]
        public async Task<IActionResult> RemoveNote(string id,[FromQuery] string? mc, [FromQuery] string? force){
            try
            {
                if (mc?.ToLower() != "note" && mc?.ToLower() != "coin"){
                    return BadRequest(new { success = false, error = "Bad request" });
                }
                // var unlockUnit = mc == "note" ? 1 : 2;

                // Query MachineRequests where Status is WIP
                var wips = await _context.MachineRequests.FirstOrDefaultAsync(wip => wip.ID == int.Parse(id));
                
                var validateWip = CollectMoneyUtils.ValidateWipRequest(wips);
                if (!validateWip.IsValid){
                    return BadRequest(new {success=false, error=validateWip.ErrorMessage});
                }

                if (force == null || force.ToUpper() != "TRUE"){
                    if (wips == null || !MC_IDLE_REMOVE.Contains(wips.StatusNote) || !MC_IDLE_REMOVE.Contains(wips.StatusCoin)){
                        return BadRequest(new { success = false, error = $"Machine is NOT idle." });
                    }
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
                return StatusCode(500, new { success = false, error = "Something went wrong at server side" });
            }
        }

        // Endpoint PATCH /api/endofday/{id}/finish
        [HttpPatch("{id}/finish")]
        public async Task<IActionResult> FinishEndoOfDay(string id){
            try
            {
                // Query MachineRequests where Status is WIP
                var wips = await _context.MachineRequests.FirstOrDefaultAsync(wip => wip.ID == int.Parse(id));
                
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
                    message = $"Finishing End of day process."
                });
            }
            catch (Exception ex)
            {
                // Log the error message to the console
                Console.WriteLine($"An error occurred: {ex.Message}");
                Console.WriteLine($"Stack Trace: {ex.StackTrace}");
                return StatusCode(500, new { success = false, error = "Something went wrong at server side" });
            }
        }
    }
}