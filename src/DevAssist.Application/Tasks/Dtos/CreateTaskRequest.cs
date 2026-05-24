using System.ComponentModel.DataAnnotations;

namespace DevAssist.Application.Tasks.Dtos;

public sealed class CreateTaskRequest
{
    [Required, StringLength(200, MinimumLength = 1)]
    public string Title { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Description { get; set; }

    [StringLength(10000)]
    public string? CodeContext { get; set; }
}
