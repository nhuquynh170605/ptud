namespace Course.Basic.DTOs.Courses;

public class CourseResponseDto
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int Credits { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}
