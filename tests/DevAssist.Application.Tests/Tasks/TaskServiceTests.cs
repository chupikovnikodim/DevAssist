using DevAssist.Application.Exceptions;
using DevAssist.Application.Tasks;
using DevAssist.Application.Tasks.Dtos;
using DevAssist.Application.Time;
using DevAssist.Domain.Ai;
using DevAssist.Domain.Tasks;
using FluentAssertions;
using NSubstitute;
using TaskStatus = DevAssist.Domain.Tasks.TaskStatus;

namespace DevAssist.Application.Tests.Tasks;

public sealed class TaskServiceTests
{
    private readonly ITaskRepository _repo = Substitute.For<ITaskRepository>();
    private readonly IClock _clock = Substitute.For<IClock>();
    private readonly DateTime _now = new(2026, 5, 25, 10, 0, 0, DateTimeKind.Utc);

    public TaskServiceTests()
    {
        _clock.UtcNow.Returns(_now);
    }

    private TaskService Sut() => new(_repo, _clock);

    [Fact]
    public async Task CreateAsync_persists_task_and_returns_response()
    {
        var request = new CreateTaskRequest { Title = "Implement JWT" };

        var result = await Sut().CreateAsync(request, CancellationToken.None);

        result.Title.Should().Be("Implement JWT");
        result.Status.Should().Be(TaskStatus.Draft);
        await _repo.Received(1).AddAsync(
            Arg.Is<DevTask>(t => t.Title == "Implement JWT" && t.Status == TaskStatus.Draft),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetByIdAsync_throws_NotFound_when_missing()
    {
        var id = Guid.NewGuid();
        _repo.GetByIdAsync(id, Arg.Any<CancellationToken>()).Returns((DevTask?)null);

        var act = async () => await Sut().GetByIdAsync(id, CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task DeleteAsync_calls_repository_delete()
    {
        var task = DevTask.Create("Sample", null, null, _now);
        _repo.GetByIdAsync(task.Id, Arg.Any<CancellationToken>()).Returns(task);

        await Sut().DeleteAsync(task.Id, CancellationToken.None);

        await _repo.Received(1).DeleteAsync(task, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ToggleSubtaskAsync_cascades_to_Completed_when_all_done()
    {
        var task = DevTask.Create("Two-step", null, null, _now);
        task.ApplyDecomposition(new[]
        {
            new SubtaskDraft("A", 1),
            new SubtaskDraft("B", 2)
        }, _now);
        _repo.GetByIdAsync(task.Id, Arg.Any<CancellationToken>()).Returns(task);

        var sut = Sut();
        var subA = task.Subtasks.First(s => s.Order == 1).Id;
        var subB = task.Subtasks.First(s => s.Order == 2).Id;

        await sut.ToggleSubtaskAsync(task.Id, subA, SubtaskStatus.Done, CancellationToken.None);
        var resp = await sut.ToggleSubtaskAsync(task.Id, subB, SubtaskStatus.Done, CancellationToken.None);

        resp.Status.Should().Be(TaskStatus.Completed);
        resp.Subtasks.Should().OnlyContain(s => s.Status == SubtaskStatus.Done);
    }
}
