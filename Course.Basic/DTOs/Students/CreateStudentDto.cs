using System.ComponentModel.DataAnnotations;

namespace Course.Basic.DTOs.Students;

public class CreateStudentDto
{
    [Required(ErrorMessage = "Student Code is required.")]
    [StringLength(20, ErrorMessage = "Student Code cannot exceed 20 characters.")]
    public string StudentCode { get; set; } = string.Empty;

    [Required(ErrorMessage = "Full Name is required.")]
    [StringLength(200, ErrorMessage = "Full Name cannot exceed 200 characters.")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Invalid Email format.")]
    [StringLength(200, ErrorMessage = "Email cannot exceed 200 characters.")]
    public string Email { get; set; } = string.Empty;
}
