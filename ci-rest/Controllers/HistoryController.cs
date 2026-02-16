using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;
using MyApi.Model;

namespace MyApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")] // -> /api/history
    public class HistoryController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public HistoryController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Endpoint: GET /api/history?date=2024-08-23&id=1&reqId=REQ12345
        [HttpGet]
        public async Task<IActionResult> GetHistoryByDate([FromQuery] string date, [FromQuery] int? id, [FromQuery] string? reqId, [FromQuery] string? type)
        {
            DateTime queryDate;

            // Check if date is provided and parse it, otherwise use today's date
            if (string.IsNullOrEmpty(date) || !DateTime.TryParse(date, out queryDate))
            {
                queryDate = DateTime.Today;
            }

            var allowedTypes = new[] { "sale", "dispense", "refill", "endofday" };

            // Check if type is either null or included in the allowedTypes array
            if (!string.IsNullOrEmpty(type) && !allowedTypes.Contains(type.ToLower()))
            {
                return BadRequest(new { success = false, error = "Invalid 'type' parameter. Allowed values are: 'sale', 'dispense', 'refill', 'endofday'." });
            }

            try
            {
                // Start with the base query filtering by date
                var query = _context.MachineRequests.Where(mr => mr.DateTimeReq.Date == queryDate.Date);

                // Apply additional filters if id and reqId are provided
                if (id.HasValue)
                {
                    query = query.Where(mr => mr.ID == id.Value);
                }

                if (!string.IsNullOrEmpty(reqId))
                {
                    query = query.Where(mr => mr.ReqID == reqId);
                }

                if (!string.IsNullOrEmpty(type))
                {
                    string prefix = type.ToLower() switch
                    {
                        "sale" => "SAL_",
                        "dispense" => "DSP_",
                        "refill" => "RFL_",
                        "endofday" => "RCS_",
                        _ => ""
                    };

                    // Apply prefix filter to reqId if it is provided
                    if (!string.IsNullOrEmpty(prefix))
                    {
                        query = query.Where(mr => EF.Functions.Like(mr.ReqID, $"{prefix}%"));
                    }
                }

                var sales = await query.ToListAsync();

                // Return an empty array if no records are found
                return Ok(new
                {
                    success = true,
                    data = sales.ToList()
                });
            }
            catch (Exception)
            {
                return StatusCode(500, new { success = false, error = "Something went wrong at server side" });
            }
        }
    }
}
