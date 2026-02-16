using Microsoft.AspNetCore.Mvc;

namespace MyApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")] // -> /api/health
    public class HealthController : ControllerBase
    {
        [HttpGet]
        public IActionResult GetHealthStatus(){
        return Ok(new
            {
                status = "healthy"
            });
        }
    }

}