using Course.Basic.DTOs.Courses;
using Course.Basic.DTOs.Enrollments;
using Course.Basic.Exceptions;
using Course.Basic.Repositories;
using Course.Basic.Services;

namespace Course.Basic.Tests;

public class Program
{
    public static void Main(string[] args)
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("===================================================================");
        Console.WriteLine(" RUNNING ARCHITECTURE & BUSINESS RULE VERIFICATION TEST SUITE (TH4)");
        Console.WriteLine("===================================================================\n");
        Console.ResetColor();

        int passedTests = 0;
        int failedTests = 0;

        void RunTest(string testName, Action testAction)
        {
            try
            {
                testAction();
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine($"[PASS] {testName}");
                Console.ResetColor();
                passedTests++;
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"[FAIL] {testName}");
                Console.WriteLine($"       Reason: {ex.Message}");
                Console.ResetColor();
                failedTests++;
            }
        }

        // -------------------------------------------------------------
        // Test Case 1: TH4 5.3 Business Rule - Inactive Course Rejection
        // -------------------------------------------------------------
        RunTest("TH4 5.3 Rule: Cannot enroll a student in an INACTIVE course (throws BusinessRuleException)", () =>
        {
            var mockCourseRepo = new InMemoryCourseRepository();
            var mockStudentRepo = new InMemoryStudentRepository();
            var mockEnrollmentRepo = new InMemoryEnrollmentRepository();

            mockStudentRepo.AddAsync(new Student(1, "SV001", "Nguyen An", "an@gmail.com")).Wait();
            mockCourseRepo.AddAsync(new Course(2, "AI101", "Artificial Intelligence", 5, isActive: false)).Wait();

            var service = new EnrollmentService(mockEnrollmentRepo, mockCourseRepo, mockStudentRepo);

            bool threw = false;
            try
            {
                service.EnrollStudentAsync(new EnrollStudentDto { StudentId = 1, CourseId = 2 }).GetAwaiter().GetResult();
            }
            catch (BusinessRuleException ex)
            {
                threw = true;
                if (!ex.Message.Contains("inactive", StringComparison.OrdinalIgnoreCase))
                {
                    throw new Exception($"Expected inactive explanation in exception message, got: {ex.Message}");
                }
            }

            if (!threw)
            {
                throw new Exception("Expected BusinessRuleException was not thrown when enrolling in inactive course.");
            }
        });

        // -------------------------------------------------------------
        // Test Case 2: TH4 5.3 Business Rule - Active Course Enrollment
        // -------------------------------------------------------------
        RunTest("TH4 5.3 Rule: Can enroll a student in an ACTIVE course successfully", () =>
        {
            var mockCourseRepo = new InMemoryCourseRepository();
            var mockStudentRepo = new InMemoryStudentRepository();
            var mockEnrollmentRepo = new InMemoryEnrollmentRepository();

            mockStudentRepo.AddAsync(new Student(1, "SV001", "Nguyen An", "an@gmail.com")).Wait();
            mockCourseRepo.AddAsync(new Course(1, "CS101", "C# Fundamentals", 3, isActive: true)).Wait();

            var service = new EnrollmentService(mockEnrollmentRepo, mockCourseRepo, mockStudentRepo);

            var result = service.EnrollStudentAsync(new EnrollStudentDto { StudentId = 1, CourseId = 1 }).GetAwaiter().GetResult();

            if (result.CourseId != 1 || result.StudentId != 1)
            {
                throw new Exception("Enrollment returned incorrect IDs.");
            }
            if (result.CourseCode != "CS101" || result.StudentCode != "SV001")
            {
                throw new Exception("Enrollment returned incorrect codes in DTO response.");
            }
        });

        // -------------------------------------------------------------
        // Test Case 3: Course not found validation
        // -------------------------------------------------------------
        RunTest("Validation: Enroll in non-existent course throws NotFoundException", () =>
        {
            var mockCourseRepo = new InMemoryCourseRepository();
            var mockStudentRepo = new InMemoryStudentRepository();
            var mockEnrollmentRepo = new InMemoryEnrollmentRepository();

            mockStudentRepo.AddAsync(new Student(1, "SV001", "Nguyen An", "an@gmail.com")).Wait();

            var service = new EnrollmentService(mockEnrollmentRepo, mockCourseRepo, mockStudentRepo);

            bool threw = false;
            try
            {
                service.EnrollStudentAsync(new EnrollStudentDto { StudentId = 1, CourseId = 999 }).GetAwaiter().GetResult();
            }
            catch (NotFoundException)
            {
                threw = true;
            }

            if (!threw) throw new Exception("Expected NotFoundException was not thrown.");
        });

        // -------------------------------------------------------------
        // Test Case 4: Duplicate enrollment prevention
        // -------------------------------------------------------------
        RunTest("Conflict: Enrolling in the same course twice throws ConflictException", () =>
        {
            var mockCourseRepo = new InMemoryCourseRepository();
            var mockStudentRepo = new InMemoryStudentRepository();
            var mockEnrollmentRepo = new InMemoryEnrollmentRepository();

            mockStudentRepo.AddAsync(new Student(1, "SV001", "Nguyen An", "an@gmail.com")).Wait();
            mockCourseRepo.AddAsync(new Course(1, "CS101", "C# Fundamentals", 3, isActive: true)).Wait();

            var service = new EnrollmentService(mockEnrollmentRepo, mockCourseRepo, mockStudentRepo);

            // First enrollment succeeds
            service.EnrollStudentAsync(new EnrollStudentDto { StudentId = 1, CourseId = 1 }).GetAwaiter().GetResult();

            // Second enrollment should throw ConflictException
            bool threw = false;
            try
            {
                service.EnrollStudentAsync(new EnrollStudentDto { StudentId = 1, CourseId = 1 }).GetAwaiter().GetResult();
            }
            catch (ConflictException)
            {
                threw = true;
            }

            if (!threw) throw new Exception("Expected ConflictException for duplicate enrollment was not thrown.");
        });

        // -------------------------------------------------------------
        // Test Case 5: CourseService prevents duplicate course code
        // -------------------------------------------------------------
        RunTest("CourseService: Create with existing code throws ConflictException", () =>
        {
            var mockCourseRepo = new InMemoryCourseRepository();
            mockCourseRepo.AddAsync(new Course(1, "CS101", "C# Fundamentals", 3, true)).Wait();

            var service = new CourseService(mockCourseRepo);

            bool threw = false;
            try
            {
                service.CreateAsync(new CreateCourseDto
                {
                    Code = "CS101",
                    Name = "Duplicate Course",
                    Credits = 4,
                    IsActive = true
                }).GetAwaiter().GetResult();
            }
            catch (ConflictException)
            {
                threw = true;
            }

            if (!threw) throw new Exception("Expected ConflictException for duplicate course code was not thrown.");
        });

        // -------------------------------------------------------------
        // Test Case 6: CourseService Search query
        // -------------------------------------------------------------
        RunTest("CourseService: Search endpoint finds matching courses by Name or Code", () =>
        {
            var mockCourseRepo = new InMemoryCourseRepository();
            mockCourseRepo.AddAsync(new Course(1, "CS101", "C# Fundamentals", 3, true)).Wait();
            mockCourseRepo.AddAsync(new Course(2, "DB101", "Database Systems", 4, true)).Wait();

            var service = new CourseService(mockCourseRepo);

            var results = service.SearchAsync("data").GetAwaiter().GetResult();
            if (results.Count != 1 || results[0].Code != "DB101")
            {
                throw new Exception($"Expected 1 result with Code DB101, got {results.Count} results.");
            }
        });

        Console.WriteLine();
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine($"===================================================================");
        Console.WriteLine($" SUMMARY: {passedTests} PASSED, {failedTests} FAILED");
        Console.WriteLine($"===================================================================");
        Console.ResetColor();

        if (failedTests > 0)
        {
            Environment.Exit(1);
        }
    }
}

// -------------------------------------------------------------
// In-Memory Test Repositories (demonstrating Dependency Injection decoupling)
// -------------------------------------------------------------
public class InMemoryCourseRepository : ICourseRepository
{
    private readonly List<Course> _courses = new();

    public Task<List<Course>> GetAllAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(_courses.ToList());

    public Task<Course?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_courses.FirstOrDefault(c => c.Id == id));

    public Task<List<Course>> SearchAsync(string keyword, CancellationToken cancellationToken = default) =>
        Task.FromResult(_courses.Where(c => c.Code.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                                            c.Name.Contains(keyword, StringComparison.OrdinalIgnoreCase)).ToList());

    public Task<bool> ExistsByCodeAsync(string code, int? excludingId = null, CancellationToken cancellationToken = default) =>
        Task.FromResult(_courses.Any(c => c.Code.Equals(code, StringComparison.OrdinalIgnoreCase) && (!excludingId.HasValue || c.Id != excludingId.Value)));

    public Task<Course> AddAsync(Course course, CancellationToken cancellationToken = default)
    {
        if (course.Id == 0) course.Id = _courses.Count + 1;
        _courses.Add(course);
        return Task.FromResult(course);
    }

    public Task UpdateAsync(Course course, CancellationToken cancellationToken = default)
    {
        var existing = _courses.FirstOrDefault(c => c.Id == course.Id);
        if (existing is not null)
        {
            existing.Code = course.Code;
            existing.Name = course.Name;
            existing.Credits = course.Credits;
            existing.IsActive = course.IsActive;
        }
        return Task.CompletedTask;
    }

    public Task DeleteAsync(Course course, CancellationToken cancellationToken = default)
    {
        _courses.RemoveAll(c => c.Id == course.Id);
        return Task.CompletedTask;
    }
}

public class InMemoryStudentRepository : IStudentRepository
{
    private readonly List<Student> _students = new();

    public Task<List<Student>> GetAllAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(_students.ToList());

    public Task<Student?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_students.FirstOrDefault(s => s.Id == id));

    public Task<bool> ExistsByCodeAsync(string studentCode, int? excludingId = null, CancellationToken cancellationToken = default) =>
        Task.FromResult(_students.Any(s => s.StudentCode.Equals(studentCode, StringComparison.OrdinalIgnoreCase) && (!excludingId.HasValue || s.Id != excludingId.Value)));

    public Task<Student> AddAsync(Student student, CancellationToken cancellationToken = default)
    {
        if (student.Id == 0) student.Id = _students.Count + 1;
        _students.Add(student);
        return Task.FromResult(student);
    }

    public Task UpdateAsync(Student student, CancellationToken cancellationToken = default)
    {
        var existing = _students.FirstOrDefault(s => s.Id == student.Id);
        if (existing is not null)
        {
            existing.StudentCode = student.StudentCode;
            existing.FullName = student.FullName;
            existing.Email = student.Email;
        }
        return Task.CompletedTask;
    }

    public Task DeleteAsync(Student student, CancellationToken cancellationToken = default)
    {
        _students.RemoveAll(s => s.Id == student.Id);
        return Task.CompletedTask;
    }
}

public class InMemoryEnrollmentRepository : IEnrollmentRepository
{
    private readonly List<Enrollment> _enrollments = new();

    public Task<List<Enrollment>> GetAllAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(_enrollments.ToList());

    public Task<Enrollment?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_enrollments.FirstOrDefault(e => e.Id == id));

    public Task<bool> ExistsAsync(int studentId, int courseId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_enrollments.Any(e => e.StudentId == studentId && e.CourseId == courseId));

    public Task<Enrollment> AddAsync(Enrollment enrollment, CancellationToken cancellationToken = default)
    {
        if (enrollment.Id == 0) enrollment.Id = _enrollments.Count + 1;
        _enrollments.Add(enrollment);
        return Task.FromResult(enrollment);
    }
}
