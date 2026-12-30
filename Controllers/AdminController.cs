using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using StudyHub.Api.Services;

namespace StudyHub.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AdminController(IConfiguration configuration, StudyTaskStore store) : ControllerBase
{
    // Educational API-key guard. No real credentials are checked into Git.
    // Configure StudyHub__AdminKey at runtime to try the successful request.
    [HttpGet("summary")]
    public IActionResult Summary()
    {
        string? configured = configuration["StudyHub:AdminKey"];
        string provided = Request.Headers["X-StudyHub-Key"].ToString();
        if (string.IsNullOrWhiteSpace(configured) || string.IsNullOrWhiteSpace(provided) ||
            !CryptographicOperations.FixedTimeEquals(
                SHA256.HashData(Encoding.UTF8.GetBytes(configured)),
                SHA256.HashData(Encoding.UTF8.GetBytes(provided))))
            return Problem(statusCode: 403, title: "Forbidden", detail: "A valid demonstration admin key is required.");

        var tasks = store.List();
        return Ok(new { access = "admin", tasks = tasks.Length, completed = tasks.Count(t => t.IsCompleted) });
    }
}
