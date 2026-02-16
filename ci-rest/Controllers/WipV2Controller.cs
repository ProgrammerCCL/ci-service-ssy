using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyApi.Model;

namespace MyApi.Controllers
{
    /// <summary>
    /// Controller for handling WIP (Work In Progress) related requests.
    /// </summary>
    [ApiController]
    [Route("api/v2")]
    public class WipV2Controller : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        /// <summary>
        /// Initializes a new instance of the <see cref="WipV2Controller"/> class.
        /// </summary>
        /// <param name="context">The application database context.</param>
        public WipV2Controller(ApplicationDbContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Endpoint : GET /api/v2/wip
        /// Gets the WIP (Work In Progress) records based on the provided id or request id.
        /// If neither id nor request id is provided, returns all records with status "WIP".
        /// </summary>
        /// <param name="id">The optional id of the WIP record.</param>
        /// <param name="reqId">The optional request id of the WIP record.</param>
        /// <returns>A list of WIP records or a single WIP record based on the provided parameters.</returns>
        [HttpGet("wip")]
        public async Task<IActionResult> GetWip([FromQuery] string? id, [FromQuery] string? reqId, [FromQuery] string? error)
        {
            if (!int.TryParse(id, out var parsedId) && !string.IsNullOrEmpty(id))
            {
                return BadRequest(new { success = false, error = "Incorrect request parameter" });
            }

            try
            {
                var wipQuery = _context.MachineRequests.AsQueryable();

                // Single WIP specify id or reqId
                if (parsedId > 0 || !string.IsNullOrEmpty(reqId))
                {
                    if (parsedId > 0)
                    {
                        wipQuery = wipQuery.Where(mc => mc.ID == parsedId);
                    }

                    if (!string.IsNullOrEmpty(reqId))
                    {
                        wipQuery = wipQuery.Where(mc => mc.ClientReqID == reqId);
                    }

                    var wip = await wipQuery.FirstOrDefaultAsync();
                    if (wip == null)
                    {
                        return NotFound(new { success = false, error = "No WIP record found" });
                    }

                    return Ok(new { success = true, data = wip });
                }

                // All Errorr WIP
                if (!string.IsNullOrEmpty(error) && error == "true"){
                    var errWips = await wipQuery.Where(mc => mc.Status == "ERROR").ToListAsync();
                    return Ok(new { success = true, data = errWips });
                }
                
                // All WIP
                var wips = await wipQuery.Where(mc => mc.Status == "WIP").ToListAsync();
                return Ok(new { success = true, data = wips });
                
            }
            catch (Exception ex)
            {
                // Log the error message to the console
                Console.WriteLine($"An error occurred: {ex.Message}");
                Console.WriteLine($"Stack Trace: {ex.StackTrace}");
                return StatusCode(500, new { success = false, error = "Something went wrong at server side" });
            }
        }

        /// <summary>
        /// Endpoint: DELETE /api/v2/wip/{id}
        /// Cancels a WIP (Work In Progress) record by updating its status to "CANCELED".
        /// </summary>
        /// <param name="id">The required ID of the WIP record to cancel.</param>
        /// <returns>
        /// A response indicating the success or failure of the cancellation:
        /// - 200: WIP successfully canceled.
        /// - 400: Invalid or missing ID parameter.
        /// - 404: WIP record not found.
        /// - 500: Internal server error occurred during the operation.
        /// </returns>
        [HttpDelete("wip/{id}")]
        public async Task<IActionResult> CancelWip(string? id){
            if (string.IsNullOrEmpty(id))
            {
                return BadRequest(new { success = false, error = "id is required." });
            }

            if (!Int64.TryParse(id, out var idInt))
            {
                return BadRequest(new { success = false, error = "id must be a valid number." });
            }

            var wip = await _context.MachineRequests.FirstOrDefaultAsync(mr => mr.ID == idInt);

            if (wip == null)
            {
                return NotFound(new { success = false, error = "WIP not found" });
            }

            if (wip.Status == "CANCELED")
            {
                return BadRequest(new { success = false, error = "WIP is already canceled." });
            }

            wip.Status = "CANCELED";

            try
            {
                await _context.SaveChangesAsync();
                return Ok(new { success = true, wipId = wip.ID, message = "WIP was canceled" });
            }
            catch (Exception)
            {
                // Log the exception here (e.g., using ILogger)
                return StatusCode(500, new { success = false, error = "Something went wrong at the server side." });
            }
        }
    }
}
