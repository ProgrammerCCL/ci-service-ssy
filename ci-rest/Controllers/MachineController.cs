using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyApi.Model;
using MyApi.Utils;
using MyApi.DTO;
using Culculation;

namespace MyApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class MachineController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        // private readonly Dictionary<string, string> _modelType;
        private readonly Dictionary<string, TransPrefixEntry> _transPrefix;

        private readonly bool _isWithMachine;

        private readonly Class1 _mathService;

        public MachineController(ApplicationDbContext context,IConfiguration configuration)
        {
            try{
                _context = context;

                _isWithMachine = configuration.GetValue<bool>("MachineSetting:withMachine") == true;

                // _modelType = configuration.GetSection("MachineConfig:ModelType").Get<Dictionary<string, string>>()
                //     ?? throw new ArgumentNullException(nameof(configuration));
                
                _transPrefix = configuration.GetSection("TransPrefix").Get<Dictionary<string, TransPrefixEntry>>()
                    ?? throw new ArgumentNullException(nameof(configuration));

                if (_isWithMachine){
                    _mathService = new Class1();
                }
            }catch(Exception ex){
                // Log the error message to the console
                Console.WriteLine($"An error occurred: {ex.Message}");
                Console.WriteLine($"Stack Trace: {ex.StackTrace}");
            }
        }

        // GET: api/machine
        [HttpGet]
        public async Task<IActionResult> GetAllMachine([FromQuery] string noteOnly = "false")
        {
            // Retrieve all machines from the database
            var machinesQuery = _context.Machine.AsQueryable();
            bool isNoteOnly = noteOnly != null && noteOnly.ToLower() == "true";

            // Filter by noteOnly
            if (isNoteOnly)
            {
                // Filter machines where the model is in the noteModels list
                machinesQuery = machinesQuery.Where(m => m.McType == "note");
            }

            // Execute the query and order by SetCode
            var machines = await machinesQuery
                .OrderBy(m => m.SetCode)
                .ToListAsync();

            return Ok(new { success = true, data = machines });
        }

        // GET: api/machine/{id}
        [HttpGet("{id}")]
        public async Task<IActionResult> GetMachineById(string id)
        {
            try
            {
                var machine = await _context.Machine.FirstOrDefaultAsync(mc => mc.Id == id);
                if (machine == null)
                {
                    return NotFound(new { success = false, error = "Machine not found" });
                }

                return Ok(new { success = true, data = machine });
            }
            catch (Exception)
            {
                return StatusCode(500, new { success = false, error = "Something went wrong at server side" });
            }
        }
    
        // POST: api/machine/{id}/reset
        [HttpPost("{id}/reset")]
        public async Task<IActionResult> PatchResetMachineById(string id, CreateResetDTO? request){
            if (request == null)
                {
                    return BadRequest(new { success = false, error = "Request body is missing" });
                }

                if (!ModelState.IsValid)
                {
                    return BadRequest(new { success = false, error = "Missing required values" });
                }

                var txPrefix = _transPrefix["RESET"].Prefix;
                var txReqId = $"{txPrefix}_{request.ReqId}";

            // Start a new transaction
            using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                var machine = await _context.Machine.FirstOrDefaultAsync(mc => mc.Id == id);
                if (machine == null)
                {
                    return NotFound(new { success = false, error = "Machine not found" });
                }

                // * Reset Machine allow for all type of wip
                // Check if Machine is available?
                // var existsWip = await _context.MachineRequests
                //     .AnyAsync(mr => mr.Status == "WIP" || mr.Status == "ERROR" );

                // if (existsWip)
                // {
                //     return Conflict(new { success = false, error = "The Machine Status is currently Work in Process. or unavailable" });
                // }

                // Explicitly assigning values to newSale
                var newReset = new MachineRequest
                {
                    ReqID = txReqId,
                    ClientReqID = request.ReqId,
                    POSID = request.PosId,
                    MachineID = id,
                    Request = "reset",
                    DateTimeReq = DateTime.Now,
                    Cancel_Request = false,
                    Status = "WIP"
                };

                _context.MachineRequests.Add(newReset);
                await _context.SaveChangesAsync();

                // Send a message to another service if the request is a sale
                if (_isWithMachine){
                    _mathService.SendMessage("ID(" + newReset.ID + ")");
                    var messageToSend = "Reset";
                    _mathService.SendMessage(messageToSend);
                }

                await transaction.CommitAsync();

                return StatusCode(201,new { 
                    success = true, 
                    message = "Reset created successfully", 
                    wipId = newReset.ID, 
                    // data = JsonUtils.ConvertMachineRequestToJson(newReset) 
                    data = newReset
                });

            }catch (Exception ex)
            {
                // Log the error message to the console
                Console.WriteLine($"An error occurred: {ex.Message}");
                Console.WriteLine($"Stack Trace: {ex.StackTrace}");
                return StatusCode(500, new { success = false, error = "Something went wrong at server side" });
            }
        }
    }
}
