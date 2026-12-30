using Microsoft.AspNetCore.Mvc;
using StudyHub.Api.Models;
using StudyHub.Api.Services;

namespace StudyHub.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TasksController(StudyTaskStore store) : ControllerBase
{
    [HttpGet]
    public ActionResult<IEnumerable<StudyTask>> GetAll([FromQuery] bool? completed, [FromQuery] string? course)
    {
        var result = store.List().Where(t =>
            (completed == null || t.IsCompleted == completed) &&
            (string.IsNullOrWhiteSpace(course) || t.Course.Contains(course.Trim(), StringComparison.OrdinalIgnoreCase)));
        return Ok(result);
    }

    [HttpGet("{id:int}")]
    public ActionResult<StudyTask> GetById(int id)
    {
        var task = store.Find(id);
        return task is null ? NotFound(new ProblemDetails { Status = 404, Title = "Task not found" }) : Ok(task);
    }

    [HttpPost]
    public ActionResult<StudyTask> Create(TaskRequest request)
    {
        if (request.Title.Trim().Length < 2 || request.Course.Trim().Length < 2)
            return BadRequest(new ProblemDetails { Status = 400, Title = "Title and course require at least two characters" });
        var task = store.Create(request);
        return task is null
            ? Conflict(new ProblemDetails { Status = 409, Title = "A task with this title and course already exists" })
            : CreatedAtAction(nameof(GetById), new { id = task.Id }, task);
    }

    [HttpPut("{id:int}")]
    public ActionResult<StudyTask> Update(int id, TaskRequest request)
    {
        if (request.Title.Trim().Length < 2 || request.Course.Trim().Length < 2)
            return BadRequest(new ProblemDetails { Status = 400, Title = "Title and course require at least two characters" });
        var (task, conflict) = store.Update(id, request);
        if (conflict) return Conflict(new ProblemDetails { Status = 409, Title = "Duplicate task" });
        return task is null ? NotFound(new ProblemDetails { Status = 404, Title = "Task not found" }) : Ok(task);
    }

    [HttpPatch("{id:int}/complete")]
    public ActionResult<StudyTask> Complete(int id)
    {
        var task = store.Complete(id);
        return task is null ? NotFound(new ProblemDetails { Status = 404, Title = "Task not found" }) : Ok(task);
    }

    [HttpDelete("{id:int}")]
    public IActionResult Delete(int id) => store.Delete(id)
        ? NoContent() : NotFound(new ProblemDetails { Status = 404, Title = "Task not found" });

    [HttpGet("stats")]
    public IActionResult Stats()
    {
        var tasks = store.List();
        return Ok(new { total = tasks.Length, completed = tasks.Count(t => t.IsCompleted),
            remaining = tasks.Count(t => !t.IsCompleted), plannedMinutes = tasks.Sum(t => (long)t.Minutes) });
    }
}
