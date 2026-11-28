using Course.Basic.Data;
using Microsoft.EntityFrameworkCore;

namespace Course.Basic.Repositories;

public class CourseRepository(CourseDbContext db) : ICourseRepository
{
    public Task<List<Course>> GetAllAsync(CancellationToken cancellationToken = default) =>
        db.Courses.AsNoTracking().OrderBy(course => course.Id).ToListAsync(cancellationToken);

    public Task<Course?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        db.Courses.FirstOrDefaultAsync(course => course.Id == id, cancellationToken);

    public Task<List<Course>> SearchAsync(string keyword, CancellationToken cancellationToken = default)
    {
        string lowerKeyword = keyword.ToLower();
        return db.Courses.AsNoTracking()
            .Where(c => c.Code.ToLower().Contains(lowerKeyword) || c.Name.ToLower().Contains(lowerKeyword))
            .OrderBy(c => c.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<bool> ExistsByCodeAsync(string code, int? excludingId = null, CancellationToken cancellationToken = default) =>
        db.Courses.AnyAsync(
            course => course.Code.ToLower() == code.ToLower() &&
                      (!excludingId.HasValue || course.Id != excludingId.Value),
            cancellationToken);

    public async Task<Course> AddAsync(Course course, CancellationToken cancellationToken = default)
    {
        db.Courses.Add(course);
        await db.SaveChangesAsync(cancellationToken);
        return course;
    }

    public async Task UpdateAsync(Course course, CancellationToken cancellationToken = default)
    {
        db.Courses.Update(course);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Course course, CancellationToken cancellationToken = default)
    {
        db.Courses.Remove(course);
        await db.SaveChangesAsync(cancellationToken);
    }
}
