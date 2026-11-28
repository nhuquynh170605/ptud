using System.ComponentModel.DataAnnotations;

namespace Course.Basic.DTOs.Courses;

public class CreateCourseDto
{
    [Required(ErrorMessage = "Course Code is required.")]
    [StringLength(20, ErrorMessage = "Course Code cannot exceed 20 characters.")]
    public string Code { get; set; } = string.Empty;

    [Required(ErrorMessage = "Course Name is required.")]
    [StringLength(200, ErrorMessage = "Course Name cannot exceed 200 characters.")]
    public string Name { get; set; } = string.Empty;

    [Range(1, 6, ErrorMessage = "Credits must be between 1 and 6.")]
    public int Credits { get; set; }

    public bool IsActive { get; set; } = true;
}
