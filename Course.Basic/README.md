# TH4 – Application Architecture & Clean Layered Architecture

Báo cáo và hướng dẫn chi tiết dự án thực hành môn **Phát Triển Ứng Dụng HTTT Hiện Đại** – Giai đoạn 1 (Learn to Build): **TH4 – Application Architecture**.

---

## 1. Cấu trúc thư mục (Target Architecture)

Mini project đã được refactor toàn diện theo mô hình kiến trúc phân lớp (Layered Architecture) với nguyên lý **Separation of Concerns (Tách biệt mối quan tâm)**:

```text
Course.Basic
├── Controllers/
│   ├── CoursesController.cs          # Tiếp nhận HTTP request cho Courses, gọi Service
│   ├── StudentsController.cs         # Tiếp nhận HTTP request cho Students, gọi Service
│   └── EnrollmentsController.cs      # Tiếp nhận HTTP request cho Enrollments (TH4 5.3)
├── DTOs/
│   ├── Courses/                      # CourseResponseDto, CreateCourseDto, UpdateCourseDto
│   ├── Students/                     # StudentResponseDto, CreateStudentDto, UpdateStudentDto
│   └── Enrollments/                  # EnrollStudentDto, EnrollmentResponseDto
├── Entities/
│   ├── Course.cs                     # Thực thể Course (Code, Name, Credits, IsActive, CreatedAt)
│   ├── Student.cs                    # Thực thể Student (StudentCode, FullName, Email)
│   └── Enrollment.cs                 # Thực thể Enrollment (StudentId, CourseId, EnrolledAt)
├── Repositories/
│   ├── ICourseRepository.cs & CourseRepository.cs
│   ├── IStudentRepository.cs & StudentRepository.cs
│   └── IEnrollmentRepository.cs & EnrollmentRepository.cs
├── Services/
│   ├── ICourseService.cs & CourseService.cs
│   ├── IStudentService.cs & StudentService.cs
│   └── IEnrollmentService.cs & EnrollmentService.cs
├── Data/
│   ├── CourseDbContext.cs            # EF Core DbContext cấu hình quan hệ & seed data
│   └── Migrations/                   # Các migration quản lý lịch sử schema database
├── Exceptions/
│   ├── BusinessRuleException.cs      # Lỗi vi phạm quy tắc nghiệp vụ (HTTP 400)
│   ├── ConflictException.cs          # Lỗi xung đột dữ liệu, trùng lặp mã (HTTP 409)
│   └── NotFoundException.cs          # Lỗi không tìm thấy tài nguyên (HTTP 404)
├── Middleware/
│   └── GlobalExceptionHandlingMiddleware.cs  # Bắt exception tập trung, chuẩn ProblemDetails (RFC 7807)
├── Program.cs                        # Cấu hình Web API, DI container, Pipeline & Swagger
└── appsettings.json                  # Cấu hình chung của ứng dụng
```

---

## 2. Các yêu cầu Refactor đã thực hiện (Mục 5.2)

### 2.1. Controller không truy cập DbContext trực tiếp

- Trước khi refactor: `StudentsController` inject trực tiếp `CourseDbContext` và thực hiện các câu query LINQ / SaveChanges ngay trong controller.
- Sau khi refactor: Các Controllers (`CoursesController`, `StudentsController`, `EnrollmentsController`) hoàn toàn độc lập với DbContext; chỉ phụ thuộc vào `ICourseService`, `IStudentService`, `IEnrollmentService`.

### 2.2. Áp dụng DTO (Data Transfer Objects)

- **Lý do tách DTO khỏi Entity:**
  1. Tránh lỗ hổng Over-posting / Mass Assignment: Client không thể tự ý sửa các trường nhạy cảm hoặc trường tự sinh (ví dụ `Id`, `CreatedAt`).
  2. Ẩn thông tin nội bộ của cơ sở dữ liệu khỏi người dùng API.
  3. Linh hoạt định dạng dữ liệu đầu vào và đầu ra mà không làm xáo trộn cấu trúc bảng trong DB.
- **Các DTO được tạo:**
  - `CreateCourseDto`, `UpdateCourseDto`, `CourseResponseDto`
  - `CreateStudentDto`, `UpdateStudentDto`, `StudentResponseDto`
  - `EnrollStudentDto`, `EnrollmentResponseDto`

### 2.3. Tách Repository Pattern – Lợi ích và Trade-off

- **Lợi ích:**
  - Tập trung và đóng gói toàn bộ logic truy vấn dữ liệu (I/O, database) vào một nơi duy nhất.
  - Tách biệt hoàn toàn tầng nghiệp vụ (Service) khỏi chi tiết công nghệ lưu trữ (EF Core / SQL / NoSQL).
  - Tăng khả năng viết Unit Test: Có thể dễ dàng mock Repository (`InMemoryCourseRepository`) để kiểm thử tầng Service mà không cần kết nối DB thật.
- **Trade-off (Đánh đổi):**
  - Tăng độ phức tạp (thêm interface, thêm class đóng vai trò trung gian).
  - Vì bản thân EF Core `DbSet` đã được coi là một triển khai của Repository Pattern, việc bọc thêm một lớp Repository bên ngoài đôi khi bị coi là lặp abstraction (redundant abstraction) nếu dự án chỉ có các thao tác CRUD cơ bản.

### 2.4. Validation rõ ràng & Trả lỗi chuẩn

- **Validation đầu vào (Input Format Validation):** Đặt tại DTO sử dụng `System.ComponentModel.DataAnnotations` (`[Required]`, `[StringLength]`, `[Range]`, `[EmailAddress]`). Tự động trả về `400 Bad Request` dạng ProblemDetails khi dữ liệu sai định dạng.
- **Validation nghiệp vụ (Domain / Business Rule Validation):** Đặt tại Service và Entity (`course.Validate()`, kiểm tra trùng lặp mã code, kiểm tra tính tồn tại, kiểm tra trạng thái khóa học).

### 2.5. Cơ chế xử lý Exception thống nhất (Global Exception Handling Middleware)

- Loại bỏ hoàn toàn các khối `try/catch` lặp lại tại các Controller.
- Sử dụng `GlobalExceptionHandlingMiddleware` đặt ở đầu pipeline của ASP.NET Core:
  - Bắt `NotFoundException` -> trả về HTTP `404 Not Found` (ProblemDetails).
  - Bắt `ConflictException` -> trả về HTTP `409 Conflict` (ProblemDetails).
  - Bắt `BusinessRuleException` -> trả về HTTP `400 Bad Request` (ProblemDetails).
  - Bắt `ArgumentException` -> trả về HTTP `400 Bad Request` (ProblemDetails).
  - Bắt Unhandled Exceptions -> ghi log chi tiết và trả về HTTP `500 Internal Server Error`.
  - Phản hồi tuân thủ chuẩn quốc tế **RFC 7807 (Problem Details for HTTP APIs)** với `Content-Type: application/problem+json`.

### 2.6. Dependency Injection (DI)

Kết nối chuẩn theo chuỗi: `Controller -> Service -> Repository -> DbContext`:

```csharp
// Repositories
builder.Services.AddScoped<ICourseRepository, CourseRepository>();
builder.Services.AddScoped<IStudentRepository, StudentRepository>();
builder.Services.AddScoped<IEnrollmentRepository, EnrollmentRepository>();

// Services
builder.Services.AddScoped<ICourseService, CourseService>();
builder.Services.AddScoped<IStudentService, StudentService>();
builder.Services.AddScoped<IEnrollmentService, EnrollmentService>();
```

---

## 3. TH4 5.3 Nâng cao – Business Rule nhỏ

### 3.1. Mô tả yêu cầu bằng lời (Requirement)

> **Quy tắc:** "Một Course đã ở trạng thái Inactive (`IsActive == false`) thì không được phép đăng ký mới cho sinh viên."

Quy trình đăng ký môn học (`EnrollStudentAsync`):

1. Kiểm tra sinh viên có tồn tại trong hệ thống hay không. Nếu không, trả về lỗi 404 (NotFound).
2. Kiểm tra khóa học có tồn tại trong hệ thống hay không. Nếu không, trả về lỗi 404 (NotFound).
3. **Kiểm tra Business Rule:** Nếu khóa học có `IsActive == false`, từ chối thao tác và ném `BusinessRuleException` với thông điệp: _"Course '...' is inactive and cannot accept new student enrollments."_ -> HTTP 400 Bad Request.
4. Kiểm tra sinh viên đã đăng ký khóa học này trước đó chưa. Nếu đã đăng ký, ném `ConflictException` -> HTTP 409 Conflict.
5. Nếu tất cả điều kiện thỏa mãn, tạo bản ghi `Enrollment` mới, lưu vào cơ sở dữ liệu và trả về HTTP 201 Created.

### 3.2. Xác định Layer chịu trách nhiệm kiểm tra Rule & Giải thích lý do

- **Layer chịu trách nhiệm:** **Service Layer (`EnrollmentService`)**.
- **Giải thích vì sao:**
  - _Controller_ chỉ là tầng giao tiếp (Presentation/Transport): Nhiệm vụ của nó là nhận HTTP request, ánh xạ tham số vào DTO và trả về status code HTTP tương ứng. Không được đặt logic nghiệp vụ ở Controller để tránh coupling với giao thức HTTP.
  - _Repository_ chỉ là tầng truy cập dữ liệu (Data Access): Nhiệm vụ của nó chỉ là truy vấn (Read) hoặc lưu trữ (Write) dữ liệu với DB, không nên chứa quy tắc nghiệp vụ vì sẽ làm giảm tính tái sử dụng và vi phạm Single Responsibility Principle.
  - _Entity_: Có thể kiểm tra tính toàn vẹn trạng thái nội tại của bản thân nó, nhưng use case đăng ký môn học liên quan đến sự phối hợp giữa nhiều Aggregate/Entity khác nhau (`Student`, `Course`, `Enrollment`).
  - Do đó, **Service Layer** là nơi lý tưởng nhất để điều phối use case, kiểm tra các điều kiện tiên quyết và thực thi các quy tắc nghiệp vụ.

### 3.3. Kịch bản kiểm chứng tự động (Test Suite)

Dự án đã có sẵn bộ test `Course.Basic.Tests` kiểm thử đầy đủ cả 2 trường hợp hợp lệ và không hợp lệ:

1. **Trường hợp không hợp lệ (Invalid):** Đăng ký vào môn học có `IsActive = false` -> Hệ thống ném `BusinessRuleException` với thông báo lỗi rõ ràng.
2. **Trường hợp hợp lệ (Valid):** Đăng ký vào môn học có `IsActive = true` -> Tạo bản ghi `Enrollment` thành công và trả về DTO chứa thông tin khóa học và sinh viên.
3. **Các kịch bản bổ sung:** Khóa học không tồn tại (404), Sinh viên không tồn tại (404), Đăng ký trùng lặp (409), Tạo trùng mã môn học (409), Tìm kiếm môn học theo từ khóa (Search).

---

## 4. Hướng dẫn chạy dự án

### 4.1. Cấu hình Connection String qua User Secrets

Không hard-code password trong mã nguồn. Thiết lập thông qua `dotnet user-secrets`:

```powershell
cd Course.Basic
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=course_basic;Username=postgres;Password=MAT_KHAU_CUA_BAN"
```

### 4.2. Cập nhật Database (EF Core Migration)

Chạy migration để cập nhật bảng `Courses`, `Students`, và `Enrollments`:

```powershell
cd Course.Basic
dotnet ef database update
```

### 4.3. Chạy Web API

```powershell
cd Course.Basic
dotnet run
```

Mở Swagger UI tại: `http://localhost:5000/swagger` (hoặc cổng được hiển thị trong terminal).

### 4.4. Chạy bộ kiểm thử tự động (Unit Test Suite)

Chạy bộ kiểm thử để xác nhận 100% các kịch bản kiến trúc và Business Rule hoạt động chính xác:

```powershell
dotnet run --project Course.Basic.Tests --no-build
```

---

## 5. Danh sách Endpoints API

| Method     | Endpoint                          | Mô tả                                                     | HTTP Status Codes                                                                |
| ---------- | --------------------------------- | --------------------------------------------------------- | -------------------------------------------------------------------------------- |
| **GET**    | `/api/courses`                    | Lấy danh sách tất cả khóa học                             | `200 OK`                                                                         |
| **GET**    | `/api/courses/{id}`               | Lấy thông tin chi tiết một khóa học                       | `200 OK`, `404 Not Found`                                                        |
| **GET**    | `/api/courses/search?keyword=...` | Tìm kiếm khóa học theo mã hoặc tên (Checkpoint TH2)       | `200 OK`                                                                         |
| **POST**   | `/api/courses`                    | Thêm mới khóa học (Validate mã, tên, credits 1-6)         | `201 Created`, `400 Bad Request`, `409 Conflict`                                 |
| **PUT**    | `/api/courses/{id}`               | Cập nhật thông tin khóa học                               | `204 NoContent`, `400 Bad Request`, `404 Not Found`, `409 Conflict`              |
| **DELETE** | `/api/courses/{id}`               | Xóa một khóa học                                          | `204 NoContent`, `404 Not Found`                                                 |
| **GET**    | `/api/students`                   | Lấy danh sách sinh viên                                   | `200 OK`                                                                         |
| **GET**    | `/api/students/{id}`              | Lấy chi tiết sinh viên theo ID                            | `200 OK`, `404 Not Found`                                                        |
| **POST**   | `/api/students`                   | Thêm mới sinh viên                                        | `201 Created`, `400 Bad Request`, `409 Conflict`                                 |
| **PUT**    | `/api/students/{id}`              | Cập nhật thông tin sinh viên                              | `204 NoContent`, `400 Bad Request`, `404 Not Found`, `409 Conflict`              |
| **DELETE** | `/api/students/{id}`              | Xóa một sinh viên                                         | `204 NoContent`, `404 Not Found`                                                 |
| **GET**    | `/api/enrollments`                | Lấy danh sách đăng ký môn học                             | `200 OK`                                                                         |
| **GET**    | `/api/enrollments/{id}`           | Lấy chi tiết lượt đăng ký                                 | `200 OK`, `404 Not Found`                                                        |
| **POST**   | `/api/enrollments`                | Đăng ký môn học mới cho sinh viên (Áp dụng Business Rule) | `201 Created`, `400 Bad Request` (nếu Inactive), `404 Not Found`, `409 Conflict` |

---

## 6. Checklist tự kiểm tra trước khi nộp (Mục 8)

| Tiêu chí                                               | Trạng thái | Ghi chú minh chứng                                                                                    |
| ------------------------------------------------------ | ---------- | ----------------------------------------------------------------------------------------------------- |
| `dotnet build` không lỗi                               | ĐẠT        | 0 Error, 0 Warning                                                                                    |
| API khởi động được trên máy sạch sau khi cấu hình      | ĐẠT        | Swagger/OpenAPI được bật sẵn, đọc config qua User Secrets                                             |
| Migration chạy được                                    | ĐẠT        | Migration `20261106044741_AddEnrollmentTable` tạo bảng an toàn                                        |
| CRUD hoạt động và status code hợp lý                   | ĐẠT        | 200, 201, 204, 400, 404, 409 chuẩn RESTful                                                            |
| Không hard-code password/secret trong source           | ĐẠT        | Dùng User Secrets `builder.Configuration.AddUserSecrets`                                              |
| Không để business logic chính trong Controller         | ĐẠT        | Logic chuyển 100% vào `CourseService`, `StudentService`, `EnrollmentService`                          |
| Luồng request từ Controller đến DB và response         | ĐẠT        | `Controller (DTO)` -> `Service (Business & Mapping)` -> `Repository` -> `DbContext (Entity)`          |
| Async/await dùng cho I/O nào                           | ĐẠT        | `ToListAsync()`, `FirstOrDefaultAsync()`, `SaveChangesAsync()` đối với I/O mạng/ổ cứng tới PostgreSQL |
| Giải thích LINQ query                                  | ĐẠT        | Dùng `AnyAsync()`, `Where()`, `OrderBy()`, `Include()`, `Select()` tối ưu                             |
| Chỉ ra một validation/business rule và cách kiểm chứng | ĐẠT        | Rule: Course Inactive không được đăng ký mới; kiểm chứng bằng Test Suite (6/6 Pass)                   |
