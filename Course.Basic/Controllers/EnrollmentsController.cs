using Course.Basic.DTOs.Enrollments;
using Course.Basic.Services;
using Microsoft.AspNetCore.Mvc;

namespace Course.Basic.Controllers;

[ApiController]
[Route("api/[controller]")]
public class EnrollmentsController(IEnrollmentService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<EnrollmentResponseDto>>> GetAll(
        CancellationToken cancellationToken) =>
        Ok(await service.GetAllAsync(cancellationToken));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<EnrollmentResponseDto>> GetById(
        int id,
        CancellationToken cancellationToken)
    {
        var enrollment = await service.GetByIdAsync(id, cancellationToken);
        return Ok(enrollment);
    }

    [HttpPost]
    public async Task<ActionResult<EnrollmentResponseDto>> Enroll(
        [FromBody] EnrollStudentDto dto,
        CancellationToken cancellationToken)
    {
        var created = await service.EnrollStudentAsync(dto, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }
}
