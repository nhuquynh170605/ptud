# Hệ thống Quản trị Kinh doanh (QTKD) – Phase 2

Dự án thực hành Phase 2 (Tuần 05–07) môn **Phát triển ứng dụng Hệ thống thông tin hiện đại**.

## 1. Cấu trúc thư mục

```text
.
├── QTKD.slnx                 # Solution chính của Phase 2
├── src/
│   └── QTKD.Api/             # ASP.NET Core Web API (.NET 10)
│       ├── Controllers/      # API endpoints (CustomersController, ContractsController)
│       ├── DTOs/             # Data Transfer Objects
│       ├── Entities/         # Customer, Contract, PriceList, PriceItem
│       ├── Repositories/     # Tầng truy cập dữ liệu
│       ├── Services/         # Tầng xử lý nghiệp vụ
│       ├── Data/             # QtkdDbContext & Migrations
│       ├── Exceptions/       # Custom exceptions
│       ├── Middleware/       # GlobalExceptionHandlingMiddleware (ProblemDetails)
│       ├── Program.cs        # DI container & HTTP pipeline
│       └── appsettings.json  # Cấu hình chung (không chứa mật khẩu DB)
├── tests/                    # Thư mục kiểm thử tự động (Tuần 07)
│   ├── QTKD.UnitTests/       # Unit test quy tắc nghiệp vụ (CTR-01, CTR-02, CTR-03, Customer, Pricing)
│   └── QTKD.IntegrationTests/# Integration test API + DB (TC01–TC08, luồng demo end-to-end)
└── docs/                     # Tài liệu thiết kế, kiến trúc và minh chứng
    ├── architecture.md       # Sơ đồ thành phần và ER diagram
    ├── week6-api-and-rules.md# Tài liệu API & quy tắc nghiệp vụ Tuần 06
    └── week7-test-report.md  # Báo cáo kiểm thử & bảng TC01–TC08 (Tuần 07)
```

## 2. Yêu cầu môi trường

- .NET SDK 10.0+
- PostgreSQL 16+ (đang chạy trên `localhost:5432`)
- Công cụ EF Core CLI (`dotnet-ef`):
  ```bash
  dotnet tool install --global dotnet-ef
  ```

## 3. Cấu hình Database (PostgreSQL)

File `src/QTKD.Api/appsettings.json` chỉ lưu chuỗi kết nối mẫu **không chứa mật khẩu**:

```json
"ConnectionStrings": {
  "DefaultConnection": "Host=localhost;Port=5432;Database=qtkd_db;Username=postgres"
}
```

Nếu PostgreSQL của bạn yêu cầu mật khẩu, cấu hình bằng **User Secrets** (không commit lên Git):

```bash
dotnet user-secrets init --project src/QTKD.Api
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=qtkd_db;Username=postgres;Password=YOUR_PASSWORD" --project src/QTKD.Api
```

Hoặc đặt biến môi trường `ConnectionStrings__DefaultConnection`.

## 4. Chạy Migration và khởi tạo dữ liệu mẫu

```bash
dotnet ef database update --project src/QTKD.Api
```

Lệnh trên sẽ tự động tạo database `qtkd_db` (nếu chưa có), tạo 4 bảng (`customers`, `contracts`, `price_lists`, `price_items`) cùng khóa chính/khóa ngoại và dữ liệu mẫu:

- 2 khách hàng (`Công ty TNHH Hoàng Hà`, `Công ty Cổ phần Thành Công`)
- 1 hợp đồng ở trạng thái `Draft` (`HD-2026-001`)
- 1 bảng giá (`Bảng giá dịch vụ chuẩn 2026`) với 2 dịch vụ (`SRV-WEB-01`, `SRV-MAINT-01`)

## 5. Khởi động API và kiểm thử hai Endpoint

Chạy ứng dụng Web API:

```bash
dotnet run --project src/QTKD.Api
```

Mở Swagger UI tại địa chỉ hiển thị trên console (ví dụ `http://localhost:5000/swagger`) hoặc gọi trực tiếp bằng `curl`:

1. **Lấy danh sách khách hàng:**
   ```bash
   curl http://localhost:5000/api/customers
   ```
2. **Lấy chi tiết hợp đồng theo Id:**
   ```bash
   curl http://localhost:5000/api/contracts/1
   ```
3. **Đối chiếu trực tiếp trong PostgreSQL:**
   ```bash
   PGCLIENTENCODING=UTF8 psql -h localhost -p 5432 -U postgres -d qtkd_db -c "SELECT \"Id\", \"Name\", \"Status\" FROM customers;"
   PGCLIENTENCODING=UTF8 psql -h localhost -p 5432 -U postgres -d qtkd_db -c "SELECT \"Id\", \"ContractNo\", \"CustomerId\", \"Status\" FROM contracts;"
   ```

## 6. Chạy kiểm thử tự động (Tuần 07)

Chạy toàn bộ unit test và integration test (sử dụng database kiểm thử riêng SQLite in-memory, không ảnh hưởng PostgreSQL `qtkd_db`):

```bash
dotnet test QTKD.slnx
```

Xuất báo cáo TRX riêng cho từng project:

```bash
dotnet test tests/QTKD.UnitTests/QTKD.UnitTests.csproj --logger "trx;LogFileName=unit-tests.trx" --results-directory docs/test-results
dotnet test tests/QTKD.IntegrationTests/QTKD.IntegrationTests.csproj --logger "trx;LogFileName=integration-tests.trx" --results-directory docs/test-results
```

Chi tiết bảng **TC01–TC08** và kết quả kiểm thử xem tại [docs/week7-test-report.md](docs/week7-test-report.md).

