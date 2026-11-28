using Course.Basic.DTOs.Enrollments;
using Course.Basic.Exceptions;
using Course.Basic.Repositories;

namespace Course.Basic.Services;

public class EnrollmentService(
    IEnrollmentRepository enrollmentRepository,
    ICourseRepository courseRepository,
    IStudentRepository studentRepository) : IEnrollmentService
{
    public async Task<List<EnrollmentResponseDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var enrollments = await enrollmentRepository.GetAllAsync(cancellationToken);
        return enrollments.Select(MapToResponseDto).ToList();
    }

    public async Task<EnrollmentResponseDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var enrollment = await enrollmentRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(Enrollment), id);

        return MapToResponseDto(enrollment);
    }

    public async Task<EnrollmentResponseDto> EnrollStudentAsync(EnrollStudentDto dto, CancellationToken cancellationToken = default)
    {
        // 1. Verify student exists
        var student = await studentRepository.GetByIdAsync(dto.StudentId, cancellationToken)
            ?? throw new NotFoundException(nameof(Student), dto.StudentId);

        // 2. Verify course exists
        var course = await courseRepository.GetByIdAsync(dto.CourseId, cancellationToken)
            ?? throw new NotFoundException(nameof(Course), dto.CourseId);

        // 3. Business Rule check: Inactive course cannot be registered
        if (!course.IsActive)
        {
            throw new BusinessRuleException(
                $"Course '{course.Name}' ({course.Code}) is inactive and cannot accept new student enrollments.");
        }

        // 4. Check if student already enrolled in this course
        if (await enrollmentRepository.ExistsAsync(dto.StudentId, dto.CourseId, cancellationToken))
        {
            throw new ConflictException(
                $"Student '{student.FullName}' ({student.StudentCode}) is already enrolled in course '{course.Code}'.");
        }

        // 5. Create new enrollment
        var enrollment = new Enrollment
        {
            StudentId = student.Id,
            CourseId = course.Id,
            EnrolledAt = DateTime.UtcNow
        };

        var created = await enrollmentRepository.AddAsync(enrollment, cancellationToken);
        created.Student = student;
        created.Course = course;

        return MapToResponseDto(created);
    }

    private static EnrollmentResponseDto MapToResponseDto(Enrollment enrollment) =>
        new()
        {
            Id = enrollment.Id,
            StudentId = enrollment.StudentId,
            StudentCode = enrollment.Student?.StudentCode ?? string.Empty,
            StudentName = enrollment.Student?.FullName ?? string.Empty,
            CourseId = enrollment.CourseId,
            CourseCode = enrollment.Course?.Code ?? string.Empty,
            CourseName = enrollment.Course?.Name ?? string.Empty,
            EnrolledAt = enrollment.EnrolledAt
        };
}
