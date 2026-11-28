namespace Course.Basic.Repositories;

public interface IEnrollmentRepository
{
    Task<List<Enrollment>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<Enrollment?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> ExistsAsync(int studentId, int courseId, CancellationToken cancellationToken = default);
    Task<Enrollment> AddAsync(Enrollment enrollment, CancellationToken cancellationToken = default);
}
