using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Course.Basic;

[Table("Students")]
public class Student
{
    public int Id { get; set; }

    [Required]
    [StringLength(20)]
    public string StudentCode { get; set; } = string.Empty;

    [Required]
    [StringLength(200)]
    public string FullName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(200)]
    public string Email { get; set; } = string.Empty;

    public Student() { }

    public Student(
        int id,
        string studentCode,
        string fullName,
        string email)
    {
        Id = id;
        StudentCode = studentCode;
        FullName = fullName;
        Email = email;
    }

    public void DisplayInfo()
    {
        Console.WriteLine(
            $"ID: {Id}, StudentCode: {StudentCode}, " +
            $"Name: {FullName}, Email: {Email}");
    }

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(Email))
        {
            throw new ArgumentException("Student Email is required.");
        }
    }
}
