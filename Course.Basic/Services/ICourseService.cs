using Course.Basic.DTOs.Courses;

namespace Course.Basic.Services;

public interface ICourseService
{
    Task<List<CourseResponseDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<CourseResponseDto> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<List<CourseResponseDto>> SearchAsync(string? keyword, CancellationToken cancellationToken = default);
    Task<CourseResponseDto> CreateAsync(CreateCourseDto dto, CancellationToken cancellationToken = default);
    Task UpdateAsync(int id, UpdateCourseDto dto, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}
