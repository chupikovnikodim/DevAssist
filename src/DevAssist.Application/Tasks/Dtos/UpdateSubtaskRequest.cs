using System.ComponentModel.DataAnnotations;
using DevAssist.Domain.Tasks;

namespace DevAssist.Application.Tasks.Dtos;

public sealed class UpdateSubtaskRequest
{
    [Required]
    public SubtaskStatus? Status { get; set; }
}
