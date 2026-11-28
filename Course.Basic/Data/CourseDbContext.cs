using Microsoft.EntityFrameworkCore;

namespace Course.Basic.Data;

public class CourseDbContext(DbContextOptions<CourseDbContext> options)
    : DbContext(options)
{
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<Student> Students => Set<Student>();
    public DbSet<Enrollment> Enrollments => Set<Enrollment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Course>(entity =>
        {
            entity.ToTable("Courses");
            entity.HasIndex(course => course.Code).IsUnique();
            entity.Property(course => course.Code).HasMaxLength(20).IsRequired();
            entity.Property(course => course.Name).HasMaxLength(200).IsRequired();
            entity.Property(course => course.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasData(
                new Course
                {
                    Id = 1,
                    Code = "CS101",
                    Name = "C# Fundamentals",
                    Credits = 3,
                    IsActive = true
                },
                new Course
                {
                    Id = 2,
                    Code = "DB101",
                    Name = "Database",
                    Credits = 4,
                    IsActive = true
                },
                new Course
                {
                    Id = 3,
                    Code = "AI101",
                    Name = "Artificial Intelligence",
                    Credits = 5,
                    IsActive = false
                });
        });

        modelBuilder.Entity<Student>(entity =>
        {
            entity.ToTable("Students");
            entity.HasIndex(student => student.StudentCode).IsUnique();
            entity.Property(student => student.StudentCode)
                .HasMaxLength(20)
                .IsRequired();
            entity.Property(student => student.FullName)
                .HasMaxLength(200)
                .IsRequired();
            entity.Property(student => student.Email)
                .HasMaxLength(200)
                .IsRequired();

            entity.HasData(
                new Student
                {
                    Id = 1,
                    StudentCode = "SV001",
                    FullName = "Nguyen An",
                    Email = "an@gmail.com"
                },
                new Student
                {
                    Id = 2,
                    StudentCode = "SV002",
                    FullName = "Tran Binh",
                    Email = "binh@gmail.com"
                },
                new Student
                {
                    Id = 3,
                    StudentCode = "SV003",
                    FullName = "Le Chi",
                    Email = "chi@gmail.com"
                });
        });

        modelBuilder.Entity<Enrollment>(entity =>
        {
            entity.ToTable("Enrollments");
            entity.HasIndex(e => new { e.StudentId, e.CourseId }).IsUnique();

            entity.HasOne(e => e.Student)
                .WithMany()
                .HasForeignKey(e => e.StudentId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Course)
                .WithMany()
                .HasForeignKey(e => e.CourseId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.Property(e => e.EnrolledAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");
        });
    }
}
