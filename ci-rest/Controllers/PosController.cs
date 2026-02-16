// using Microsoft.AspNetCore.Mvc;
// using Microsoft.EntityFrameworkCore;
// using MyApi.Model;
// using MyApi.DTO;
// using MyApi.Utils;
// using System.Text.Json;


// using Culculation;
// using System.Runtime.Serialization;

// namespace MyApi.Controllers
// {
//     [ApiController]
//     [Route("api/[controller]")]
//     public class PosController : ControllerBase
//     {
//         private readonly ApplicationDbContext _context;
//         private readonly Dictionary<string, TransPrefixEntry> _transPrefix;

//         private const double _MIN_INV = 999;

//         private readonly bool _isWithMachine;

//         private readonly Class1 _mathService;

//         private readonly ValidationUtils _wipUtil;
//         private readonly InventoryUtils _invUtil;

//         public PosController(ApplicationDbContext context,IConfiguration configuration)
//         {
//             try{
//             _context = context;
            
//             _isWithMachine = configuration.GetValue<bool>("MachineSetting:withMachine") == true;
            
//             _transPrefix = configuration.GetSection("TransPrefix").Get<Dictionary<string, TransPrefixEntry>>()
//                       ?? throw new ArgumentNullException(nameof(configuration));

//             _wipUtil = new ValidationUtils(context);
//             _invUtil = new InventoryUtils(context,configuration);
            
//             if (_isWithMachine)
//             {
//                 _mathService = new Class1();
//             }
//             }catch(Exception ex)
//             {
//                 // Log the error message to the console
//                 Console.WriteLine($"An error occurred: {ex.Message}");
//                 Console.WriteLine($"Stack Trace: {ex.StackTrace}");
//             }
//         }

//         // Endpoint: POST /api/pos/sale
//         [HttpPost("sale")]
//         public async Task<IActionResult> CreateSale([FromBody] PosCreateSaleDTO? request)
//         {
//             if (request == null)
//             {
//                 return BadRequest(new { success = false, error = "Request body is missing" });
//             }

//             if (!ModelState.IsValid)
//             {
//                 return BadRequest(new { success = false, error = "Missing required values" });
//             }

//             if (request.Amount <= 0){
//                 return BadRequest(new {success=false, error = "Amount must more than 0"});
//             }

//             var txPrefix = _transPrefix["SALE"].Prefix;
//             var txPrintType = _transPrefix["SALE"].PrintType;
//             var txReqId = $"{txPrefix}_{request.ReqId}";

//             // Start a new transaction
//             using var transaction = await _context.Database.BeginTransactionAsync();

//             try
//             {
//                // START: New Validation with inventory diff validation
//                 var WipError = await _wipUtil.ValidateExistsWIP(request.ReqId);

//                 if (WipError != null){
//                     return WipError;
//                 }

//                 var InvChk = await _invUtil.CalculateInventoryDiff();

//                 if (!InvChk.Success){
//                     return StatusCode(500, new { success = false, error = "Something went wrong at server side" });
//                 }

//                 if (InvChk.Diff != 0){
//                     return Conflict(new {success = false, error = "Machine 'Cash Inventory' error." });
//                 }

//                 var totalCashBefore = InvChk.CurrentInventory;
//                 // END: New Validation with inventory diff validation

//                 // Validate minimum stacker
//                 var stackerValid = await _invUtil.ValidateStacker();
//                 if (!stackerValid.IsValid){
//                     return Conflict(new {success=false, error = "Low 'Cash in stacker' error."});
//                 }

//                 // Validate cassette capacity
//                 var collectionValid = await _invUtil.ValidateCassette();
//                 if (!collectionValid.Note.IsValid || !collectionValid.Coin.IsValid){
//                     return Conflict(new {success=false, error = "Full 'Cash in collection' error."});
//                 }

//                 // Validate Minimum change capability
//                 var stackerInventory = await _context.Inventory
//                     .Where(inv => inv.In_Stacker > 0)
//                     .OrderByDescending(inv => inv.Value)
//                     .ToListAsync();
                
//                 var remainingAmount = CalculationUtils.CalculateDispenseRemain(_MIN_INV,stackerInventory);

//                 // If after the loop there's still some remaining amount, it means we can't dispense the full amount
//                 if (remainingAmount > 0)
//                 {
//                     return Conflict(new { success = false, error = "Low cash error. Not enough inventory to dispense change." });
//                 }


//                 // Explicitly assigning values to newSale
//                 var newSale = new MachineRequest
//                 {
//                     ReqID = txReqId,
//                     ClientReqID = request.ReqId,
//                     POSID = request.PosId,
//                     MachineID = request.MachineId,
//                     Amount = request.Amount,
//                     Request = txPrintType,
//                     DateTimeReq = DateTime.Now,
//                     Cancel_Request = false,
//                     Status = "WIP",
//                     PrintReceipt = request.PrintReceipt != false,
//                     InvBefore = totalCashBefore
//                 };

//                 _context.MachineRequests.Add(newSale);
//                 await _context.SaveChangesAsync();

//                 // Send a message to another service if the request is a sale
//                 if (_isWithMachine){
//                     _mathService.SendMessage("ID(" + newSale.ID + ")");
//                     var messageToSend = "sale(" + newSale.Amount.ToString() + ")";
//                     _mathService.SendMessage(messageToSend);
//                 }

//                 await transaction.CommitAsync();

//                 return StatusCode(201,new { 
//                     success = true, 
//                     message = "Sale created successfully", 
//                     wipId = newSale.ID, 
//                     // data = JsonUtils.ConvertMachineRequestToJson(newSale) 
//                     data = newSale
//                 });
//             }
//             catch (Exception ex)
//             {

//                 await transaction.RollbackAsync();

//                 // Log the error message to the console
//                 Console.WriteLine($"An error occurred: {ex.Message}");
//                 Console.WriteLine($"Stack Trace: {ex.StackTrace}");

//                 return StatusCode(500, new { success = false, error = "Something went wrong at server side" });
//             }
//         }

//         // Endpoint: GET /api/pos/sale/{id}
//         [HttpGet("sale/{id}")]
//         public async Task<IActionResult> GetSale(int id)
//         {
//             try
//             {
//                 var sale = await _context.MachineRequests.FirstOrDefaultAsync(mr => mr.ID == id);

//                 if (sale == null)
//                 {
//                     return NotFound(new { success = false, error = "Incorrect ID" });
//                 }

//                 return Ok(new
//                 {
//                     success = true,
//                     data = JsonUtils.ConvertMachineRequestToJson(sale)
//                 });
//             }
//             catch (Exception)
//             {
//                 return StatusCode(500, new { success = false, error = "Something went wrong at server side" });
//             }
//         }

    
//         // Endpoint: PATCH /api/pos/sale/{id}
//         [HttpPatch("sale/{id}")]
//         public async Task<IActionResult> PatchCancelSale(int id, [FromBody] PosPatchCancelDTO request)
//         {
//             if (!ModelState.IsValid)
//             {
//                 return BadRequest(new { success = false, error = "Missing required values" });
//             }
            
//             var txPrefix = _transPrefix["SALE"].Prefix;
//             var txReqId = $"{txPrefix}_{request.ReqId}";

//             // Start a new transaction
//             using var transaction = await _context.Database.BeginTransactionAsync();

//             try
//             {
//                 // Check if a sale exists with the specified id, ReqId, and PosId
//                 var sale = await _context.MachineRequests.FirstOrDefaultAsync(mr =>
//                     mr.ID == id && mr.Status == "WIP" && mr.ReqID == txReqId);

//                 double refundAmount = sale?.Cashin ?? 0;

//                 if (sale == null)
//                 {
//                     return NotFound(new { success = false, error = "Transaction NOT found." });
//                 }else if (sale.Status != "WIP"){
//                     return BadRequest(new { success = false, error = $"Transaction status is invalid : {sale.Status}" });
//                 }else if (refundAmount > 0){
                    
//                     if (request.Force != true){  
//                         // Allow to cancel sale only if cashIn == 0
//                         return BadRequest(new { success = false, error = $"Transaction has received cash : {sale.Cashin}" });
//                     }else{
//                         // Force to cancel sale.

//                         var stackerInventory = await _context.Inventory
//                             .Where(inv => inv.In_Stacker > 0)
//                             .OrderByDescending(inv => inv.Value)
//                             .ToListAsync();

//                         double remainAmount = CalculationUtils.CalculateDispenseRemain(refundAmount,stackerInventory);

//                         // Check if cash inventory
//                         if (remainAmount > 0){
//                             return Conflict(new { success = false, error = "Not enough cash to refund." });
//                         }
//                     }
//                 }

//                 // Update the cancel request status
//                 sale.Cancel_Request = request.CancelRequest;
//                 await _context.SaveChangesAsync();

//                 if (_isWithMachine){
//                     _mathService.SendMessage("cancelsale");
//                 }

//                 await transaction.CommitAsync();

//                 return Ok(new { 
//                     success = true, 
//                     message = "Sale cancellation started", 
//                     data = JsonUtils.ConvertMachineRequestToJson(sale),
//                     });
//             }
//             catch (Exception)
//             {
//                 await transaction.RollbackAsync();
//                 return StatusCode(500, new { success = false, error = "Something went wrong at server side" });
//             }
//         }

//         // Endpoint: POST /api/pos/dispense
//         [HttpPost("dispense")]
//         public async Task<IActionResult> CreateDispense([FromBody] PosCreateDispenseDTO? request ){

//             if (request == null)
//             {
//                 return BadRequest(new { success = false, error = "Request body is missing" });
//             }

//             if (!ModelState.IsValid)
//             {
//                 return BadRequest(new { success = false, error = "Missing required values" });
//             }

//             if (request.Amount <= 0){
//                 return BadRequest(new {success=false, error = "Amount must more than 0"});
//             }

//             var txPrefix = _transPrefix["DISPENSE"].Prefix;
//             var txPrintType = _transPrefix["DISPENSE"].PrintType;
//             var txReqId = $"{txPrefix}_{request.ReqId}";

//             // Start a new transaction
//             using var transaction = await _context.Database.BeginTransactionAsync();

//             try
//             {
//                 // START: New Validation with inventory diff validation
//                 var WipError = await _wipUtil.ValidateExistsWIP(request.ReqId);

//                 if (WipError != null){
//                     return WipError;
//                 }

//                 var InvChk = await _invUtil.CalculateInventoryDiff();

//                 if (!InvChk.Success){
//                     return StatusCode(500, new { success = false, error = "Something went wrong at server side" });
//                 }

//                 if (InvChk.Diff != 0){
//                     return Conflict(new {success = false, error = "Machine 'Cash Inventory' error." });
//                 }

//                 var totalCashBefore = InvChk.CurrentInventory;
//                 // END: New Validation with inventory diff validation

//                 // Get RecycleModules inventory using In_Stacker for dispensing calculations
//                 var recycleModulesInventory = await _context.Inventory.ToDictionaryAsync(i => i.Denom, i => i.In_Stacker);

//                 var remainAmount = request.Amount;
//                 var denominations = request.Denominations; // possible null or array of DenominationDTO;

//                 if (denominations != null && denominations.Any())
//                 {
//                     // If denomination is not null -> check if their totalAmount equals to remainAmount?
//                     var totalDenominationAmount = denominations.Sum(d => Convert.ToDouble(d.Denom) * d.Qty);

//                     if (totalDenominationAmount != remainAmount)
//                     {
//                         return BadRequest(new { success = false, error = "Conflict between Amount and Denominations" });
//                     }

//                     // Check if RecycleModules inventory can dispense these denominations
//                     foreach (var denomination in denominations)
//                     {
//                         if (denomination.Qty <= 0){
//                             return BadRequest(new { success = false, error = $"Incorrect qty for ${denomination.Denom} : ${denomination.Qty}" });
//                         }

//                         if (!recycleModulesInventory.ContainsKey(denomination.Denom) || 
//                             recycleModulesInventory[denomination.Denom] < denomination.Qty)
//                         {
//                             return Conflict(new { success = false, error = $"Not enough cash to dispense : {denomination.Denom}" });
//                         }
//                     }
//                 }
//                 else
//                 {
//                     // If denomination is null -> calculate denominations from remainAmount and RecycleModules inventory
//                     denominations = CalculateDenominations(remainAmount, recycleModulesInventory);

//                     if (denominations == null || !denominations.Any())
//                     {
//                         return Conflict(new { success = false, error = "Not enough cash to dispense" });
//                     }
//                 }

//                 // Convert denominations to the expected JSON format for storage and messaging
//                 var denominationList = denominations.Select(d => new { denom = d.Denom, qty = d.Qty }).ToList();
//                 var denominationJson = JsonSerializer.Serialize(denominationList);

//                 // Assigning values to newDispense
//                 var newDispense = new MachineRequest
//                 {
//                     ReqID =  txReqId,
//                     ClientReqID = request.ReqId,
//                     POSID = request.PosId,
//                     MachineID = request.MachineId,
//                     Amount = request.Amount,
//                     Request = txPrintType,
//                     DateTimeReq = DateTime.Now,
//                     Cancel_Request = false,
//                     // Denom = denominationJson, // Replace with JSON string of Expected
//                     Status = "WIP",
//                     PrintReceipt = request.PrintReceipt != false,
//                     InvBefore = totalCashBefore
//                 };

//                 _context.MachineRequests.Add(newDispense);
//                 await _context.SaveChangesAsync();

//                 // Send a message to another service
//                 if (_isWithMachine){
//                     _mathService.SendMessage("ID("+newDispense.ID+")");
//                     var messageToSend = "CashOut("+denominationJson+")"; // JSON sgting of expected
//                     _mathService.SendMessage(messageToSend);
//                 }

//                 await transaction.CommitAsync();

//                 return Ok(new { success = true,
//                     message = "Dispense created successfully", 
//                     wipId = newDispense.ID, 
//                     // data = JsonUtils.ConvertMachineRequestToJson(newDispense) 
//                     data = newDispense 
//                 });
//             }
//             catch (Exception ex)
//             {
//                 await transaction.RollbackAsync();
//                 // Log the error message to the console
//                 Console.WriteLine($"An error occurred: {ex.Message}");
//                 Console.WriteLine($"Stack Trace: {ex.StackTrace}");
//                 return StatusCode(500, new { success = false, error = "Something went wrong at server side" });
//             }
//         }

//         // Endpoint: GET /api/pos/dispense/{id}
//         [HttpGet("dispense/{id}")]
//         public async Task<IActionResult> GetDispenseById(int id)
//         {
//             try
//             {
//                 var dispense = await _context.MachineRequests.FirstOrDefaultAsync(mr => mr.ID == id);

//                 if (dispense == null)
//                 {
//                     return NotFound(new { success = false, error = "Incorrect ID" });
//                 }

//                 return Ok(new
//                 {
//                     success = true,
//                     data = JsonUtils.ConvertMachineRequestToJson(dispense)
//                 });
//             }
//             catch (Exception)
//             {
//                 return StatusCode(500, new { success = false, error = "Something went wrong at server side" });
//             }
//         }

//         [HttpPost("refill")]
//         public async Task<IActionResult> CreateRefill([FromBody] PosCreateRefillDTO? request)
//         {
//             if (request == null)
//             {
//                 return BadRequest(new { success = false, error = "Request body is missing" });
//             }

//             if (!ModelState.IsValid)
//             {
//                 return BadRequest(new { success = false, error = "Missing required values" });
//             }

//             var trxPrefix = _transPrefix["REFILL"].Prefix;
//             var trxPrintType = _transPrefix["REFILL"].PrintType;
//             var trxReqId = $"{trxPrefix}_{request.ReqId}";

//             // Start a new transaction
//             using var transaction = await _context.Database.BeginTransactionAsync();

//             try
//             {
//                 // START: New Validation with inventory diff validation
//                 var WipError = await _wipUtil.ValidateExistsWIP(request.ReqId);

//                 if (WipError != null){
//                     return WipError;
//                 }

//                 var InvChk = await _invUtil.CalculateInventoryDiff();

//                 if (!InvChk.Success){
//                     return StatusCode(500, new { success = false, error = "Something went wrong at server side" });
//                 }

//                 if (InvChk.Diff != 0){
//                     return Conflict(new {success = false, error = "Machine 'Cash Inventory' error." });
//                 }

//                 var totalCashBefore = InvChk.CurrentInventory;
//                 // END: New Validation with inventory diff validation

//                 var newRefill = new MachineRequest
//                 {
//                     ReqID = trxReqId,
//                     ClientReqID = request.ReqId,
//                     POSID = request.PosId,
//                     MachineID = request.MachineId,
//                     Request = trxPrintType,
//                     DateTimeReq = DateTime.Now,
//                     Cancel_Request = false,
//                     Status = "WIP",
//                     PrintReceipt = request.PrintReceipt != false,
//                     InvBefore = totalCashBefore
//                 };

//                 _context.MachineRequests.Add(newRefill);
//                 await _context.SaveChangesAsync();

//                 // Send a message to another service
//                 if (_isWithMachine){
//                     _mathService.SendMessage("ID(" + newRefill.ID + ")");
//                     var messageToSend = "Replenis";
//                     _mathService.SendMessage(messageToSend);
//                 }

//                 await transaction.CommitAsync();

//                 return StatusCode(201,new { 
//                     success = true, 
//                     message = "Refill created successfully", 
//                     wipId = newRefill.ID, 
//                     // data = JsonUtils.ConvertMachineRequestToJson(newRefill) 
//                     data = newRefill 
//                 });
//             }
//             catch (Exception ex)
//             {
//                 await transaction.RollbackAsync();
//                 // Log the error message to the console
//                 Console.WriteLine($"An error occurred: {ex.Message}");
//                 Console.WriteLine($"Stack Trace: {ex.StackTrace}");

//                 return StatusCode(500, new { success = false, error = "Something went wrong at server side" });
//             }
//         }

//         // Endpoint: GET /api/pos/refill/{id}
//         [HttpGet("refill/{id}")]
//         public async Task<IActionResult> GetRefillById(int id)
//         {
//             try
//             {
//                 var refill = await _context.MachineRequests.FirstOrDefaultAsync(mr => mr.ID == id);

//                 if (refill == null)
//                 {
//                     return NotFound(new { success = false, error = "Incorrect ID" });
//                 }

//                 return Ok(new
//                 {
//                     success = true,
//                     data = JsonUtils.ConvertMachineRequestToJson(refill)
//                 });
//             }
//             catch (Exception)
//             {
//                 return StatusCode(500, new { success = false, error = "Something went wrong at server side" });
//             }
//         }

//         [HttpPatch("refill/{id}/end")]
//         public async Task<IActionResult> EndRefill(int id){
//             var trxPrefix = _transPrefix["REFILL"].Prefix;

//             try
//             {
//                 var refill = await _context.MachineRequests.FirstOrDefaultAsync(mr => mr.ID == id);

//                 if (refill == null || refill.ReqID == null)
//                 {
//                     return NotFound(new { success = false, error = "Incorrect ID" });
//                 }

//                 var reqIdSplited = refill.ReqID.Split("_");
//                 if (reqIdSplited[0] != trxPrefix || refill.Status != "WIP"){
//                     return BadRequest(new{success = false, error = "Incorrect transaction."});
//                 }

//                 if (_isWithMachine){
//                     _mathService.SendMessage("Replenis_End");
//                 }

//                 return Ok(new
//                 {
//                     success = true,
//                     message = "Refill ended", 
//                     data = JsonUtils.ConvertMachineRequestToJson(refill)
//                 });
//             }
//             catch (Exception)
//             {
//                 return StatusCode(500, new { success = false, error = "Something went wrong at server side" });
//             }


//         }

//         // -----------------

//         private DenominationDTO[] CalculateDenominations(double amount, Dictionary<string, int> inventory)
//         {
//             // Implement the logic to calculate denominations from the amount and inventory
//             var result = new List<DenominationDTO>();
//             foreach (var denom in inventory.OrderByDescending(x => float.Parse(x.Key)))
//             {
//                 int qty = (int)Math.Min(amount / float.Parse(denom.Key), denom.Value);
//                 if (qty > 0)
//                 {
//                     result.Add(new DenominationDTO { Denom = denom.Key, Qty = qty });
//                     amount -= qty * float.Parse(denom.Key);
//                 }
//                 if (amount <= 0)
//                     break;
//             }

//             return amount > 0 ? null : result.ToArray(); // If amount remains, not enough cash to dispense
//         }
//     }
// }
