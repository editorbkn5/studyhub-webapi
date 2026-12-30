using StudyHub.Api.Models;

namespace StudyHub.Api.Services;

// In-memory store for a classroom demo. A lock keeps CRUD operations atomic.
public sealed class StudyTaskStore
{
    private readonly object gate = new();
    private readonly List<StudyTask> tasks =
    [
        new(1, "Read HTTP status codes", "Web API", 30, false),
        new(2, "Practice Git commits", "Software Development", 25, true),
        new(3, "Review network protocols", "Computer Networks", 40, false)
    ];
    private int nextId = 4;

    public StudyTask[] List()
    {
        lock (gate) return tasks.ToArray();
    }

    public StudyTask? Find(int id)
    {
        lock (gate) return tasks.Find(t => t.Id == id);
    }

    public StudyTask? Create(TaskRequest request)
    {
        lock (gate)
        {
            if (Duplicate(request, null)) return null;
            var task = new StudyTask(nextId++, request.Title.Trim(), request.Course.Trim(), request.Minutes, false);
            tasks.Add(task);
            return task;
        }
    }

    public (StudyTask? Task, bool Conflict) Update(int id, TaskRequest request)
    {
        lock (gate)
        {
            int index = tasks.FindIndex(t => t.Id == id);
            if (index < 0) return (null, false);
            if (Duplicate(request, id)) return (null, true);
            var modified = tasks[index] with
            {
                Title = request.Title.Trim(), Course = request.Course.Trim(), Minutes = request.Minutes
            };
            tasks[index] = modified;
            return (modified, false);
        }
    }

    public StudyTask? Complete(int id)
    {
        lock (gate)
        {
            int index = tasks.FindIndex(t => t.Id == id);
            if (index < 0) return null;
            tasks[index] = tasks[index] with { IsCompleted = true };
            return tasks[index];
        }
    }

    public bool Delete(int id)
    {
        lock (gate) return tasks.RemoveAll(t => t.Id == id) != 0;
    }

    private bool Duplicate(TaskRequest request, int? exceptId) =>
        tasks.Any(t => t.Id != exceptId &&
            string.Equals(t.Title, request.Title.Trim(), StringComparison.OrdinalIgnoreCase) &&
            string.Equals(t.Course, request.Course.Trim(), StringComparison.OrdinalIgnoreCase));
}
