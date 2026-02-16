using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyApi.Model;
using MyApi.Utils;

namespace MyApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class WipController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public WipController(ApplicationDbContext context,IConfiguration configuration)
        {
            _context = context;
        }

        // GET: api/wip
        [HttpGet]
        public async Task<IActionResult> GetAllWip()
        {
            try
            {
                // Query MachineRequests where Status is WIP
                var wipQuery = _context.MachineRequests.AsQueryable();
                var wips = await wipQuery.Where(mc => mc.Status == "WIP").ToListAsync();

                return Ok(new { success = true, data=wips });
            }
            catch (Exception ex)
            {
                // Log the error message to the console
                Console.WriteLine($"An error occurred: {ex.Message}");
                Console.WriteLine($"Stack Trace: {ex.StackTrace}");
                return StatusCode(500, new { success = false, error = "Something went wrong at server side" });
            }
        }


        // GET: api/wip/{id}
        [HttpGet("{id}")]
        public async Task<IActionResult> GetWipById(string id)
        {
             try
            {
                // Query MachineRequests where Status is WIP
                var wips = await _context.MachineRequests.FirstOrDefaultAsync(wip => wip.ID == int.Parse(id));
                 if (wips == null)
                {
                    return NotFound(new { success = false, error = "Incorrect ID" });
                }

                return Ok(new
                {
                    success = true,
                    // data = JsonUtils.ConvertMachineRequestToJson(wips)
                    data = wips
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
