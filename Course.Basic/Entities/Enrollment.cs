using System.ComponentModel.DataAnnotations.Schema;

namespace Course.Basic;

[Table("Enrollments")]
public class Enrollment
{
    public int Id { get; set; }

    public int StudentId { get; set; }
    public Student? Student { get; set; }

    public int CourseId { get; set; }
    public Course? Course { get; set; }

    public DateTime EnrolledAt { get; set; } = DateTime.UtcNow;

    public Enrollment() { }

    public Enrollment(int studentId, int courseId)
    {
        StudentId = studentId;
        CourseId = courseId;
        EnrolledAt = DateTime.UtcNow;
    }
}
