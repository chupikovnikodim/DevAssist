using DevAssist.Application.Exceptions;
using DevAssist.Application.Tasks;
using DevAssist.Application.Tests.Fakes;
using DevAssist.Application.Time;
using DevAssist.Domain.Ai;
using DevAssist.Domain.Tasks;
using FluentAssertions;
using NSubstitute;
using TaskStatus = DevAssist.Domain.Tasks.TaskStatus;

namespace DevAssist.Application.Tests.Tasks;

public sealed class TaskDecompositionServiceTests
{
    private readonly ITaskRepository _repo = Substitute.For<ITaskRepository>();
    private readonly FakeAiAssistant _ai = new();
    private readonly IClock _clock = Substitute.For<IClock>();
    private readonly DateTime _now = new(2026, 5, 25, 10, 0, 0, DateTimeKind.Utc);

    public TaskDecompositionServiceTests() => _clock.UtcNow.Returns(_now);

    private TaskDecompositionService Sut() => new(_repo, _ai, _clock);

    [Fact]
    public async Task DecomposeAsync_applies_AI_subtasks_and_persists()
    {
        var task = DevTask.Create("Implement JWT", null, null, _now);
        _repo.GetByIdAsync(task.Id, Arg.Any<CancellationToken>()).Returns(task);
        _ai.Next = new DecompositionResult(
            new[] { new SubtaskDraft("Add package", 1), new SubtaskDraft("Configure", 2) },
            "test reasoning");

        var result = await Sut().DecomposeAsync(task.Id, CancellationToken.None);

        result.Status.Should().Be(TaskStatus.Decomposed);
        result.Subtasks.Should().HaveCount(2);
        await _repo.Received(1).UpdateAsync(task, Arg.Any<CancellationToken>());
        _ai.CallCount.Should().Be(1);
        _ai.LastTitle.Should().Be("Implement JWT");
    }

    [Fact]
    public async Task DecomposeAsync_throws_NotFound_when_task_missing()
    {
        _repo.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns((DevTask?)null);

        var act = async () => await Sut().DecomposeAsync(Guid.NewGuid(), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task DecomposeAsync_throws_when_task_already_decomposed()
    {
        var task = DevTask.Create("Already done", null, null, _now);
        task.ApplyDecomposition(new[] { new SubtaskDraft("X", 1) }, _now);
        _repo.GetByIdAsync(task.Id, Arg.Any<CancellationToken>()).Returns(task);

        var act = async () => await Sut().DecomposeAsync(task.Id, CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>();
    }
}
