using Course.Basic.DTOs.Students;

namespace Course.Basic.Services;

public interface IStudentService
{
    Task<List<StudentResponseDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<StudentResponseDto> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<StudentResponseDto> CreateAsync(CreateStudentDto dto, CancellationToken cancellationToken = default);
    Task UpdateAsync(int id, UpdateStudentDto dto, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}
