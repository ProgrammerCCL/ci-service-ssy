using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;
using MyApi.Model;
using MyApi.DTO;

namespace MyApi.Controllers
{
    [ApiController]
    [Route("api/auth/employee")]
    public class EmployeeAuthController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public EmployeeAuthController(ApplicationDbContext context)
        {
            _context = context;
        }

        // POST: /api/auth/employee
        [HttpPost]
        public async Task<IActionResult> AuthenticateEmployee([FromBody] EmployeeAuthDTO request)
        {
            if (request == null || string.IsNullOrEmpty(request.Username) || string.IsNullOrEmpty(request.Pin))
            {
                return BadRequest(new { success = false, error = "Invalid request" });
            }

            // Normalize the input by converting to lowercase
            var normalizedUsername = request.Username;
            var normalizedPin = request.Pin; // Assuming pin is case-sensitive, you might want to leave this as is

            try{
                // Perform a case-insensitive search
                var employee = await _context.Employees
                    .FirstOrDefaultAsync(e => e.Username.ToLower() == normalizedUsername && e.Pin == normalizedPin);

                if (employee == null)
                {
                    return Unauthorized(new { success = false, error = "Unauthorized" });
                }

                // If authentication is successful, return the employee details (excluding sensitive information like the pin)
                return Ok(new
                {
                    success = true,
                    user = new
                    {
                        employee.Id,
                        employee.ShopId,
                        employee.Username,
                        employee.DisplayName,
                        employee.IsManager,
                        employee.Permissions,
                        employee.Version
                    }
                });

            }catch{
                {
                return StatusCode(500, new { success = false, error = "Something went wrong on the server side" });
            }
            }

        }
    }
}
