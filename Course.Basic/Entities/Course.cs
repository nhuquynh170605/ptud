using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Course.Basic;

[Table("Courses")]
public class Course
{
    public int Id { get; set; }

    [Required]
    [StringLength(20)]
    public string Code { get; set; } = string.Empty;

    [Required]
    [StringLength(200)]
    public string Name { get; set; } = string.Empty;

    [Range(1, 6)]
    public int Credits { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }

    public Course() { }

    public Course(
        int id,
        string code,
        string name,
        int credits,
        bool isActive,
        DateTime? createdAt = null)
    {
        Id = id;
        Code = code;
        Name = name;
        Credits = credits;
        IsActive = isActive;
        CreatedAt = createdAt ?? DateTime.UtcNow;
    }

    public void DisplayInfo()
    {
        Console.WriteLine(
            $"ID: {Id}, Code: {Code}, Name: {Name}, " +
            $"Credits: {Credits}, Active: {IsActive}");
    }

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(Code))
        {
            throw new ArgumentException("Course Code is required.");
        }

        if (Credits < 1 || Credits > 6)
        {
            throw new ArgumentException("Credits must be between 1 and 6.");
        }
    }
}
