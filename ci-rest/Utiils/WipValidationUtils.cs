using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyApi.Model;

namespace MyApi.Utils{
    public class ValidationUtils{
        private readonly ApplicationDbContext _context;

        public ValidationUtils(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult?> ValidateExistsWIP(string clientReqId){
            try
        {
            // Query to check if a WIP transaction exists with a different ReqId
            var existsTrx = await _context.MachineRequests
                .FirstOrDefaultAsync(wip => wip.ClientReqID == clientReqId);

            if (existsTrx != null)
            {
                if (existsTrx.Status == "WIP")
                {
                    // Return OK if a WIP exists for the same ReqId
                    return new OkObjectResult(new
                    {
                        success = true,
                        message = "Exists WIP : " + clientReqId,
                        wipId = existsTrx.ID,
                        data = existsTrx
                    });
                }
                else
                {
                    // Return BadRequest if ReqId is duplicate
                    return new BadRequestObjectResult(new { success = false, error = "Duplicate reqId" });
                }
            }

            // Check if any other machine is currently in WIP or ERROR state
            var existsWip = await _context.MachineRequests
                .AnyAsync(mr => mr.Status == "WIP" || mr.Status == "ERROR");

            if (existsWip)
            {
                return new ConflictObjectResult(new
                {
                    success = false,
                    error = "The Machine Status is currently Work in Process or unavailable"
                });
            }

            // Validation passed, return null
            return null;
        }
        catch (Exception ex)
        {
            // Return a generic error if something went wrong
            return new ObjectResult(new
            {
                success = false,
                error = "Something went wrong at server side",
                details = ex.Message
            })
            {
                StatusCode = 500
            };
        }
        }
        
    }
}