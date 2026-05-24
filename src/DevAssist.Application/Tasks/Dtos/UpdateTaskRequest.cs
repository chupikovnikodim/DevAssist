using System.ComponentModel.DataAnnotations;
using TaskStatus = DevAssist.Domain.Tasks.TaskStatus;

namespace DevAssist.Application.Tasks.Dtos;

public sealed class UpdateTaskRequest
{
    [StringLength(200, MinimumLength = 1)]
    public string? Title { get; set; }

    [StringLength(2000)]
    public string? Description { get; set; }

    [StringLength(10000)]
    public string? CodeContext { get; set; }

    public TaskStatus? Status { get; set; }
}
