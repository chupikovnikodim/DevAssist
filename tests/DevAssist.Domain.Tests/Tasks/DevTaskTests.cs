using DevAssist.Domain.Ai;
using DevAssist.Domain.Tasks;
using FluentAssertions;
using TaskStatus = DevAssist.Domain.Tasks.TaskStatus;

namespace DevAssist.Domain.Tests.Tasks;

public class DevTaskTests
{
    [Fact]
    public void Create_with_empty_title_throws()
    {
        var act = () => DevTask.Create(title: "", description: null, codeContext: null, now: DateTime.UtcNow);
        act.Should().Throw<ArgumentException>().WithMessage("*title*");
    }

    [Fact]
    public void Create_with_valid_title_sets_draft_status()
    {
        var task = DevTask.Create("Implement JWT auth", description: null, codeContext: null, now: DateTime.UtcNow);
        task.Title.Should().Be("Implement JWT auth");
        task.Status.Should().Be(TaskStatus.Draft);
        task.Subtasks.Should().BeEmpty();
        task.Id.Should().NotBeEmpty();
    }

    [Fact]
    public void ApplyDecomposition_sets_decomposed_status_and_adds_subtasks()
    {
        var now = DateTime.UtcNow;
        var task = DevTask.Create("Implement JWT auth", null, null, now);

        var drafts = new[]
        {
            new SubtaskDraft("Add JwtBearer package", 1),
            new SubtaskDraft("Configure JwtBearer in Program.cs", 2),
            new SubtaskDraft("Add /api/auth/login endpoint", 3)
        };

        task.ApplyDecomposition(drafts, now);

        task.Status.Should().Be(TaskStatus.Decomposed);
        task.DecomposedAt.Should().Be(now);
        task.Subtasks.Should().HaveCount(3);
        task.Subtasks.Select(s => s.Title).Should().Equal(
            "Add JwtBearer package",
            "Configure JwtBearer in Program.cs",
            "Add /api/auth/login endpoint");
        task.Subtasks.Should().OnlyContain(s => s.Status == SubtaskStatus.Pending);
    }

    [Fact]
    public void ApplyDecomposition_throws_when_already_decomposed()
    {
        var now = DateTime.UtcNow;
        var task = DevTask.Create("Implement JWT auth", null, null, now);
        task.ApplyDecomposition(new[] { new SubtaskDraft("Step 1", 1) }, now);

        var act = () => task.ApplyDecomposition(new[] { new SubtaskDraft("Other", 1) }, now);

        act.Should().Throw<InvalidOperationException>().WithMessage("*already decomposed*");
    }

    [Fact]
    public void MarkSubtaskDone_cascades_to_Completed_when_all_subtasks_done()
    {
        var now = DateTime.UtcNow;
        var task = DevTask.Create("Two-step task", null, null, now);
        task.ApplyDecomposition(new[]
        {
            new SubtaskDraft("Step A", 1),
            new SubtaskDraft("Step B", 2)
        }, now);

        var subtaskIds = task.Subtasks.Select(s => s.Id).ToList();
        task.MarkSubtaskDone(subtaskIds[0], now);
        task.Status.Should().Be(TaskStatus.InProgress);

        task.MarkSubtaskDone(subtaskIds[1], now);
        task.Status.Should().Be(TaskStatus.Completed);
    }
}
