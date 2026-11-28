using System.ComponentModel.DataAnnotations;

namespace Course.Basic.DTOs.Enrollments;

public class EnrollStudentDto
{
    [Required(ErrorMessage = "StudentId is required.")]
    public int StudentId { get; set; }

    [Required(ErrorMessage = "CourseId is required.")]
    public int CourseId { get; set; }
}
