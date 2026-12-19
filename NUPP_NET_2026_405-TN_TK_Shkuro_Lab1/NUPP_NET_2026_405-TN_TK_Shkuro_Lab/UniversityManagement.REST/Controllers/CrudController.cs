using Microsoft.AspNetCore.Authorization;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using UniversityManagement.Common;

namespace UniversityManagement.REST.Controllers;

/// <summary>Спільні асинхронні CRUD-дії та узгоджені HTTP-коди.</summary>
[Authorize(Policy = "UniversityBearer")]
public abstract class CrudController<TDomain, TRead, TWrite> : ControllerBase
    where TDomain : class, IEntity
    where TRead : class
    where TWrite : class
{
    private readonly ICrudServiceAsync<TDomain> _service;
    protected CrudController(ICrudServiceAsync<TDomain> service) => _service = service;

    protected abstract TRead ToDto(TDomain element);
    protected abstract TDomain ToDomain(TWrite request, TDomain? previous);
    protected virtual Task<string?> ReferenceErrorAsync(TWrite request) => Task.FromResult<string?>(null);

    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public virtual async Task<ActionResult<IEnumerable<TRead>>> GetAll(
        [FromQuery, Range(1, int.MaxValue)] int? page = null,
        [FromQuery, Range(1, 100)] int? amount = null)
    {
        var records = page.HasValue || amount.HasValue
            ? await _service.ReadAllAsync(page ?? 1, amount ?? 10)
            : await _service.ReadAllAsync();
        return Ok(records.Select(ToDto).ToArray());
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public virtual async Task<ActionResult<TRead>> Get(Guid id)
    {
        var element = await FindAsync(id);
        return element is null ? Missing(id) : Ok(ToDto(element));
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public virtual async Task<ActionResult<TRead>> Create([FromBody] TWrite request)
    {
        var error = await ReferenceErrorAsync(request);
        if (error != null) return BadRequest(ProblemDetailsFor(400, error));
        var element = ToDomain(request, null);
        if (!await _service.CreateAsync(element))
            return Conflict(ProblemDetailsFor(409, "Запис дублює наявний або порушує обмеження бази даних."));
        return CreatedAtAction(nameof(Get), new { id = element.Id }, ToDto(await _service.ReadAsync(element.Id)));
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public virtual async Task<IActionResult> Update(Guid id, [FromBody] TWrite request)
    {
        var previous = await FindAsync(id);
        if (previous is null) return Missing(id);
        var error = await ReferenceErrorAsync(request);
        if (error != null) return BadRequest(ProblemDetailsFor(400, error));
        var updated = ToDomain(request, previous);
        updated.Id = id;
        if (await _service.UpdateAsync(updated)) return NoContent();
        if (await FindAsync(id) is null) return Missing(id);
        return Conflict(ProblemDetailsFor(409, "Оновлення порушує обмеження бази даних."));
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public virtual async Task<IActionResult> Delete(Guid id)
    {
        var element = await FindAsync(id);
        if (element is null) return Missing(id);
        if (await _service.RemoveAsync(element)) return NoContent();
        if (await FindAsync(id) is null) return Missing(id);
        return Conflict(ProblemDetailsFor(409, "Запис використовується іншими сутностями."));
    }

    protected static async Task<bool> ExistsAsync<T>(ICrudServiceAsync<T> service, Guid id)
        where T : class, IEntity
    {
        if (id == Guid.Empty) return false;
        try { await service.ReadAsync(id); return true; }
        catch (KeyNotFoundException) { return false; }
    }

    private async Task<TDomain?> FindAsync(Guid id)
    {
        try { return await _service.ReadAsync(id); }
        catch (KeyNotFoundException) { return null; }
    }

    private NotFoundObjectResult Missing(Guid id) =>
        NotFound(ProblemDetailsFor(404, $"Запис {id} не знайдено."));

    private static ProblemDetails ProblemDetailsFor(int status, string detail) => new()
    {
        Status = status, Detail = detail, Title = status switch
        {
            400 => "Некоректний запит", 404 => "Запис не знайдено", _ => "Конфлікт даних"
        }
    };
}
