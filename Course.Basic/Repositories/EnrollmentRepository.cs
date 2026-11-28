using Course.Basic.Data;
using Microsoft.EntityFrameworkCore;

namespace Course.Basic.Repositories;

public class EnrollmentRepository(CourseDbContext db) : IEnrollmentRepository
{
    public Task<List<Enrollment>> GetAllAsync(CancellationToken cancellationToken = default) =>
        db.Enrollments
            .AsNoTracking()
            .Include(e => e.Course)
            .Include(e => e.Student)
            .OrderByDescending(e => e.EnrolledAt)
            .ToListAsync(cancellationToken);

    public Task<Enrollment?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        db.Enrollments
            .AsNoTracking()
            .Include(e => e.Course)
            .Include(e => e.Student)
            .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

    public Task<bool> ExistsAsync(int studentId, int courseId, CancellationToken cancellationToken = default) =>
        db.Enrollments.AnyAsync(
            e => e.StudentId == studentId && e.CourseId == courseId,
            cancellationToken);

    public async Task<Enrollment> AddAsync(Enrollment enrollment, CancellationToken cancellationToken = default)
    {
        db.Enrollments.Add(enrollment);
        await db.SaveChangesAsync(cancellationToken);
        return enrollment;
    }
}
