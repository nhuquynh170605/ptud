# Kiến trúc Solution QTKD (Phase 2)

Solution `QTKD.slnx` được tổ chức theo mô hình phân lớp (Layered Architecture) trong `src/QTKD.Api`, tách biệt rõ ràng giữa **API Layer**, **Business Logic Layer**, và **Data Access Layer**:

```mermaid
flowchart TB
    Client["Client (Swagger / Postman / curl)"] --> MW["GlobalExceptionHandlingMiddleware"]
    MW --> Controllers["API Layer (Controllers)<br/>CustomersController, ContractsController, PriceListsController"]
    Controllers --> DTOs["DTOs<br/>Customer, Contract, Pricing DTOs"]
    Controllers --> Services["Business Logic Layer (Services)<br/>ICustomerService, IContractService, IPriceListService"]
    Services --> Repositories["Data Access Layer (Repositories)<br/>ICustomerRepository, IContractRepository, IPriceListRepository"]
    Repositories --> DbContext["QtkdDbContext (EF Core + Npgsql)"]
    DbContext --> PostgreSQL[("PostgreSQL (qtkd_db)")]
```

## Mô hình dữ liệu (Entities)

```mermaid
erDiagram
    CUSTOMER ||--o{ CONTRACT : "has many"
    PRICE_LIST ||--o{ PRICE_ITEM : "contains"

    CUSTOMER {
        int Id PK
        string Name
        string TaxCode
        string Email
        string Phone
        string Address
        string Status
        datetime CreatedAt
    }

    CONTRACT {
        int Id PK
        string ContractNo UK
        int CustomerId FK
        datetime StartDate
        datetime EndDate
        string Status
        string ContentSummary
        string AttachmentPath
        decimal TotalValue
        datetime CreatedAt
        datetime SubmittedAt
    }

    PRICE_LIST {
        int Id PK
        string Name
        datetime EffectiveDate
        bool IsActive
    }

    PRICE_ITEM {
        int Id PK
        int PriceListId FK
        string ServiceCode
        string ServiceName
        decimal UnitPrice
        string Unit
    }
```

## Thành phần chính

- **Controllers (`src/QTKD.Api/Controllers`)**: Tiếp nhận HTTP request, trả về HTTP response với DTO; không truy cập trực tiếp `QtkdDbContext`.
- **Services (`src/QTKD.Api/Services`)**: Xử lý nghiệp vụ, kiểm tra quy tắc (CTR-01, CTR-02, CTR-03, US03), ánh xạ Entity sang DTO, ném exception chuẩn (`NotFoundException`, `BusinessRuleException`, `ConflictException`).
- **Repositories (`src/QTKD.Api/Repositories`)**: Đóng gói truy vấn EF Core tới PostgreSQL.
- **Data (`src/QTKD.Api/Data`)**: `QtkdDbContext`, cấu hình quan hệ khóa ngoại, ràng buộc unique và dữ liệu mẫu (`Migrations/`).
- **Middleware & Exceptions (`src/QTKD.Api/Middleware`, `Exceptions`)**: Bắt lỗi tập trung và trả về chuẩn RFC 7807 `ProblemDetails`.
