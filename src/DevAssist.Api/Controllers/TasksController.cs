using DevAssist.Application.Exceptions;
using DevAssist.Application.Tasks;
using DevAssist.Application.Tasks.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace DevAssist.Api.Controllers;

[ApiController]
[Route("api/tasks")]
public sealed class TasksController : ControllerBase
{
    private readonly TaskService _tasks;
    private readonly TaskDecompositionService _decomposition;

    public TasksController(TaskService tasks, TaskDecompositionService decomposition)
    {
        _tasks = tasks;
        _decomposition = decomposition;
    }

    // 1. POST /api/tasks
    [HttpPost]
    [ProducesResponseType(typeof(TaskResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] CreateTaskRequest request, CancellationToken ct)
    {
        try
        {
            var created = await _tasks.CreateAsync(request, ct);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }
        catch (ArgumentException ex)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: ex.Message);
        }
    }

    // 2. GET /api/tasks
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<TaskResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> List(CancellationToken ct)
    {
        var tasks = await _tasks.ListAsync(ct);
        return Ok(tasks);
    }

    // 3. GET /api/tasks/{id}
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(TaskResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        try
        {
            return Ok(await _tasks.GetByIdAsync(id, ct));
        }
        catch (NotFoundException ex)
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, title: ex.Message);
        }
    }

    // 4. PATCH /api/tasks/{id}
    [HttpPatch("{id:guid}")]
    [ProducesResponseType(typeof(TaskResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateTaskRequest request, CancellationToken ct)
    {
        try
        {
            return Ok(await _tasks.UpdateAsync(id, request, ct));
        }
        catch (NotFoundException ex)
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, title: ex.Message);
        }
        catch (InvalidStateException ex)
        {
            return Problem(statusCode: StatusCodes.Status409Conflict, title: ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            return Problem(statusCode: StatusCodes.Status409Conflict, title: ex.Message);
        }
        catch (ArgumentException ex)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: ex.Message);
        }
    }

    // 5. DELETE /api/tasks/{id}
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        try
        {
            await _tasks.DeleteAsync(id, ct);
            return NoContent();
        }
        catch (NotFoundException ex)
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, title: ex.Message);
        }
    }

    // 6. POST /api/tasks/{id}/decompose
    [HttpPost("{id:guid}/decompose")]
    [ProducesResponseType(typeof(TaskResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Decompose(Guid id, CancellationToken ct)
    {
        try
        {
            return Ok(await _decomposition.DecomposeAsync(id, ct));
        }
        catch (NotFoundException ex)
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, title: ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            return Problem(statusCode: StatusCodes.Status409Conflict, title: ex.Message);
        }
        catch (HttpRequestException ex) when (ex.StatusCode == System.Net.HttpStatusCode.TooManyRequests)
        {
            return Problem(statusCode: StatusCodes.Status429TooManyRequests,
                title: "AI service rate limit exceeded. Try again shortly.");
        }
        catch (HttpRequestException)
        {
            return Problem(statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "AI service is unavailable. Try again later.");
        }
        catch (System.Text.Json.JsonException)
        {
            return Problem(statusCode: StatusCodes.Status500InternalServerError,
                title: "AI service returned an unexpected response.");
        }
    }

    // 7. PATCH /api/tasks/{taskId}/subtasks/{subtaskId}
    [HttpPatch("{taskId:guid}/subtasks/{subtaskId:guid}")]
    [ProducesResponseType(typeof(TaskResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ToggleSubtask(
        Guid taskId, Guid subtaskId,
        [FromBody] UpdateSubtaskRequest request, CancellationToken ct)
    {
        try
        {
            // `[ApiController]` + `[Required] SubtaskStatus?` ensures model validation rejects null status
            // before reaching this code, so `request.Status!.Value` is safe.
            return Ok(await _tasks.ToggleSubtaskAsync(taskId, subtaskId, request.Status!.Value, ct));
        }
        catch (NotFoundException ex)
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, title: ex.Message);
        }
    }
}
