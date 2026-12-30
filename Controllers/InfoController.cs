using Microsoft.AspNetCore.Mvc;

namespace StudyHub.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class InfoController : ControllerBase
{
    [HttpGet("health")]
    public IActionResult Health() => Ok(new { status = "ok", project = "StudyHub API" });

    [HttpGet]
    public IActionResult About() => Ok(new
    {
        name = "StudyHub API",
        description = "Student study planner and public data API",
        endpoints = new[] { "/api/tasks", "/api/tasks/stats", "/api/explore/weather", "/api/explore/books",
            "/api/explore/forecast", "/api/explore/rates", "/api/explore/convert", "/api/explore/holidays", "/api/admin/summary" }
    });
}
