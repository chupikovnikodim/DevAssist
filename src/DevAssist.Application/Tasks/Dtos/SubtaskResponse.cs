using DevAssist.Domain.Tasks;

namespace DevAssist.Application.Tasks.Dtos;

public sealed record SubtaskResponse(
    Guid Id,
    string Title,
    int Order,
    SubtaskStatus Status);
