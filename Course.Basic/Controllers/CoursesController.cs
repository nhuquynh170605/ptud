using Course.Basic.DTOs.Courses;
using Course.Basic.Services;
using Microsoft.AspNetCore.Mvc;

namespace Course.Basic.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CoursesController(ICourseService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<CourseResponseDto>>> GetAll(
        CancellationToken cancellationToken) =>
        Ok(await service.GetAllAsync(cancellationToken));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<CourseResponseDto>> GetById(
        int id,
        CancellationToken cancellationToken)
    {
        var course = await service.GetByIdAsync(id, cancellationToken);
        return Ok(course);
    }

    [HttpGet("search")]
    public async Task<ActionResult<IEnumerable<CourseResponseDto>>> Search(
        [FromQuery] string? keyword,
        CancellationToken cancellationToken)
    {
        var results = await service.SearchAsync(keyword, cancellationToken);
        return Ok(results);
    }

    [HttpPost]
    public async Task<ActionResult<CourseResponseDto>> Create(
        [FromBody] CreateCourseDto dto,
        CancellationToken cancellationToken)
    {
        var created = await service.CreateAsync(dto, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(
        int id,
        [FromBody] UpdateCourseDto dto,
        CancellationToken cancellationToken)
    {
        await service.UpdateAsync(id, dto, cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(
        int id,
        CancellationToken cancellationToken)
    {
        await service.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}
