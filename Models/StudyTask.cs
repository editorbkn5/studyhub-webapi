using System.ComponentModel.DataAnnotations;

namespace StudyHub.Api.Models;

public sealed record StudyTask(int Id, string Title, string Course, int Minutes, bool IsCompleted);

public sealed class TaskRequest
{
    [Required, StringLength(100, MinimumLength = 2)]
    public string Title { get; set; } = "";

    [Required, StringLength(80, MinimumLength = 2)]
    public string Course { get; set; } = "";

    [Range(1, 600)]
    public int Minutes { get; set; }
}
