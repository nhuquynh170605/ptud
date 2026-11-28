using Course.Basic.Data;
using Microsoft.EntityFrameworkCore;

namespace Course.Basic.Repositories;

public class StudentRepository(CourseDbContext db) : IStudentRepository
{
    public Task<List<Student>> GetAllAsync(CancellationToken cancellationToken = default) =>
        db.Students.AsNoTracking().OrderBy(student => student.Id).ToListAsync(cancellationToken);

    public Task<Student?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        db.Students.FirstOrDefaultAsync(student => student.Id == id, cancellationToken);

    public Task<bool> ExistsByCodeAsync(string studentCode, int? excludingId = null, CancellationToken cancellationToken = default) =>
        db.Students.AnyAsync(
            student => student.StudentCode.ToLower() == studentCode.ToLower() &&
                       (!excludingId.HasValue || student.Id != excludingId.Value),
            cancellationToken);

    public async Task<Student> AddAsync(Student student, CancellationToken cancellationToken = default)
    {
        db.Students.Add(student);
        await db.SaveChangesAsync(cancellationToken);
        return student;
    }

    public async Task UpdateAsync(Student student, CancellationToken cancellationToken = default)
    {
        db.Students.Update(student);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Student student, CancellationToken cancellationToken = default)
    {
        db.Students.Remove(student);
        await db.SaveChangesAsync(cancellationToken);
    }
}
