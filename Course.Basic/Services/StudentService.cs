using Course.Basic.DTOs.Students;
using Course.Basic.Exceptions;
using Course.Basic.Repositories;

namespace Course.Basic.Services;

public class StudentService(IStudentRepository repository) : IStudentService
{
    public async Task<List<StudentResponseDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var students = await repository.GetAllAsync(cancellationToken);
        return students.Select(MapToResponseDto).ToList();
    }

    public async Task<StudentResponseDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var student = await repository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(Student), id);

        return MapToResponseDto(student);
    }

    public async Task<StudentResponseDto> CreateAsync(CreateStudentDto dto, CancellationToken cancellationToken = default)
    {
        if (await repository.ExistsByCodeAsync(dto.StudentCode, cancellationToken: cancellationToken))
        {
            throw new ConflictException($"Student with code '{dto.StudentCode}' already exists.");
        }

        var student = new Student
        {
            StudentCode = dto.StudentCode.Trim(),
            FullName = dto.FullName.Trim(),
            Email = dto.Email.Trim()
        };

        student.Validate();
        var created = await repository.AddAsync(student, cancellationToken);
        return MapToResponseDto(created);
    }

    public async Task UpdateAsync(int id, UpdateStudentDto dto, CancellationToken cancellationToken = default)
    {
        var student = await repository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(Student), id);

        if (await repository.ExistsByCodeAsync(dto.StudentCode, excludingId: id, cancellationToken: cancellationToken))
        {
            throw new ConflictException($"Student with code '{dto.StudentCode}' already exists.");
        }

        student.StudentCode = dto.StudentCode.Trim();
        student.FullName = dto.FullName.Trim();
        student.Email = dto.Email.Trim();

        student.Validate();
        await repository.UpdateAsync(student, cancellationToken);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var student = await repository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(Student), id);

        await repository.DeleteAsync(student, cancellationToken);
    }

    private static StudentResponseDto MapToResponseDto(Student student) =>
        new()
        {
            Id = student.Id,
            StudentCode = student.StudentCode,
            FullName = student.FullName,
            Email = student.Email
        };
}
