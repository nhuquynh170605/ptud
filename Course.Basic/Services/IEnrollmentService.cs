using Course.Basic.DTOs.Enrollments;

namespace Course.Basic.Services;

public interface IEnrollmentService
{
    Task<List<EnrollmentResponseDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<EnrollmentResponseDto> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<EnrollmentResponseDto> EnrollStudentAsync(EnrollStudentDto dto, CancellationToken cancellationToken = default);
}
