using Course.Basic.DTOs.Courses;
using Course.Basic.Exceptions;
using Course.Basic.Repositories;

namespace Course.Basic.Services;

public class CourseService(ICourseRepository repository) : ICourseService
{
    public async Task<List<CourseResponseDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var courses = await repository.GetAllAsync(cancellationToken);
        return courses.Select(MapToResponseDto).ToList();
    }

    public async Task<CourseResponseDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var course = await repository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(Course), id);

        return MapToResponseDto(course);
    }

    public async Task<List<CourseResponseDto>> SearchAsync(string? keyword, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(keyword))
        {
            return await GetAllAsync(cancellationToken);
        }

        var courses = await repository.SearchAsync(keyword.Trim(), cancellationToken);
        return courses.Select(MapToResponseDto).ToList();
    }

    public async Task<CourseResponseDto> CreateAsync(CreateCourseDto dto, CancellationToken cancellationToken = default)
    {
        if (await repository.ExistsByCodeAsync(dto.Code, cancellationToken: cancellationToken))
        {
            throw new ConflictException($"Course with code '{dto.Code}' already exists.");
        }

        var course = new Course
        {
            Code = dto.Code.Trim(),
            Name = dto.Name.Trim(),
            Credits = dto.Credits,
            IsActive = dto.IsActive,
            CreatedAt = DateTime.UtcNow
        };

        course.Validate();
        var created = await repository.AddAsync(course, cancellationToken);
        return MapToResponseDto(created);
    }

    public async Task UpdateAsync(int id, UpdateCourseDto dto, CancellationToken cancellationToken = default)
    {
        var course = await repository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(Course), id);

        if (await repository.ExistsByCodeAsync(dto.Code, excludingId: id, cancellationToken: cancellationToken))
        {
            throw new ConflictException($"Course with code '{dto.Code}' already exists.");
        }

        course.Code = dto.Code.Trim();
        course.Name = dto.Name.Trim();
        course.Credits = dto.Credits;
        course.IsActive = dto.IsActive;

        course.Validate();
        await repository.UpdateAsync(course, cancellationToken);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var course = await repository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(Course), id);

        await repository.DeleteAsync(course, cancellationToken);
    }

    private static CourseResponseDto MapToResponseDto(Course course) =>
        new()
        {
            Id = course.Id,
            Code = course.Code,
            Name = course.Name,
            Credits = course.Credits,
            IsActive = course.IsActive,
            CreatedAt = course.CreatedAt
        };
}
