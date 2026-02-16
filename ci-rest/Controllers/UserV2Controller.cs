using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyApi.Model;
using MyApi.DTO;
using MyApi.Constants;

namespace MyApi.Controllers
{
    [ApiController]
    [Route("api/v2")]
    public class UserV2Controller : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly string _shopId;

        /// <summary>
        /// Initializes a new instance of the <see cref="UserV2Controller"/> class.
        /// </summary>
        /// <param name="context">The application database context.</param>
        /// <param name="configuration">The application configuration.</param>
        public UserV2Controller(ApplicationDbContext context, IConfiguration configuration)
        {
            _context = context;

            // Get the ShopId from configuration, fallback to "default-shop" if null
            _shopId = configuration["ShopCredential:SHOP_KEY"] ?? "default-shop";
        }

        // 1. GET /api/v2/user - Get all employees
        [HttpGet("user")]
        public async Task<IActionResult> GetAllUsers()
        {
            try
            {
                var employees = await _context.Employees.ToListAsync();
                return Ok(new { success = true, data = employees });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        // 2. GET /api/v2/user/{id} - Get an employee by ID
        [HttpGet("user/{id}")]
        public async Task<IActionResult> GetUserById(string id)
        {
            try
            {
                var employee = await _context.Employees.FirstOrDefaultAsync(e => e.Id == id);
                if (employee == null)
                {
                    return NotFound(new { success = false, error = "Employee not found." });
                }

                return Ok(new { success = true, data = employee });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        // 3. POST /api/v2/user - Create a new employee
        [HttpPost("user")]
        public async Task<IActionResult> CreateUser([FromBody] CreateEmployeeDTO? dto)
        {
            if (dto == null)
            {
                return BadRequest(new { success = false, error = "Request body is missing" });
            }

            if (!ModelState.IsValid)
            {
                return BadRequest(new { success = false, error = "Invalid data.", details = ModelState });
            }

            try
            {
                var exists = await _context.Employees.FirstOrDefaultAsync(e => e.Username == dto.Username);

                if (exists != null){
                    return BadRequest(new { success = false, error = "Duplicate username" });
                }

                var employee = new Employee
                {
                    Id = Guid.NewGuid().ToString(),
                    ShopId = _shopId,
                    Username = dto.Username,
                    Pin = dto.Pin,
                    DisplayName = dto.DisplayName,
                    IsManager = dto.IsManager,
                    Permissions = string.Join(",", dto.Permissions),
                    Version = 1
                };

                _context.Employees.Add(employee);
                await _context.SaveChangesAsync();

                return CreatedAtAction(nameof(GetUserById), new { id = employee.Id }, new { success = true, data = employee });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        // 4. DELETE /api/v2/user/{id} - Delete an employee
        [HttpDelete("user/{id}")]
        public async Task<IActionResult> DeleteUser(string id)
        {
            try
            {
                var employee = await _context.Employees.FirstOrDefaultAsync(e => e.Id == id);
                if (employee == null)
                {
                    return NotFound(new { success = false, error = "Employee not found." });
                }

                _context.Employees.Remove(employee);
                await _context.SaveChangesAsync();

                return Ok(new { success = true, message = "Employee deleted successfully." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        // 5. PATCH /api/v2/user/{id} - Update an employee
        [HttpPatch("user/{id}")]
        public async Task<IActionResult> UpdateUser(string id, [FromBody] UpdateEmployeeDTO? dto)
        {
            try
            {
                 if (dto == null)
                {
                    return BadRequest(new { success = false, error = "Missing request body." });
                }

                var employee = await _context.Employees.FirstOrDefaultAsync(e => e.Id == id);
                if (employee == null)
                {
                    return NotFound(new { success = false, error = "Employee not found." });
                }

                // Update fields
                employee.DisplayName = dto.DisplayName;
                employee.IsManager = dto.IsManager;
                employee.Permissions = string.Join(",", dto.Permissions); // Ensure it's stored as a comma-separated string

                await _context.SaveChangesAsync();

                return Ok(new { success = true, message = "Employee deleted successfully." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        // GET /api/v2/user/permission
        [HttpGet("user/permission")]
        public IActionResult GetAllPermissions()
        {
            try
            {
                return Ok(new { success = true, data = Permissions.AllPermissions });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }
    }
}
