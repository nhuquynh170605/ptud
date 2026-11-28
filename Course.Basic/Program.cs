using Course.Basic.Data;
using Course.Basic.Middleware;
using Course.Basic.Repositories;
using Course.Basic.Services;
using Microsoft.EntityFrameworkCore;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddUserSecrets<Program>(optional: true);

string? connectionString =
    builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "ConnectionStrings:DefaultConnection is not configured. " +
        "Set it with dotnet user-secrets.");
}

// 1. Data Context
builder.Services.AddDbContext<CourseDbContext>(options =>
    options.UseNpgsql(connectionString));

// 2. Repositories (Data Access Layer)
builder.Services.AddScoped<ICourseRepository, CourseRepository>();
builder.Services.AddScoped<IStudentRepository, StudentRepository>();
builder.Services.AddScoped<IEnrollmentRepository, EnrollmentRepository>();

// 3. Services (Business Logic Layer)
builder.Services.AddScoped<ICourseService, CourseService>();
builder.Services.AddScoped<IStudentService, StudentService>();
builder.Services.AddScoped<IEnrollmentService, EnrollmentService>();

// 4. API Controllers
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

WebApplication app = builder.Build();

// 5. Global Exception Handling Middleware (Pipeline first)
app.UseMiddleware<GlobalExceptionHandlingMiddleware>();

// 6. Swagger & HTTP Pipeline
app.UseSwagger();
app.UseSwaggerUI();

app.MapControllers();

app.Run();
