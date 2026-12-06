# Báo cáo kiểm thử & Minh chứng — Tuần 07 (QTKD Phase 2)

Tài liệu này tổng hợp kết quả kiểm thử tự động cho các chức năng đã xây dựng ở Tuần 06 (Customer, Contract, PriceList/PriceItem và US03 — Gửi hợp đồng trình duyệt), theo yêu cầu Mục 5 trong `TH_Phase2_QTKD.pdf`.

---

## 1. Cấu trúc bộ kiểm thử (Bước 14)

Bộ kiểm thử được tách thành 2 project xUnit độc lập trong thư mục `tests/` và gắn vào `QTKD.slnx`:

1. **`tests/QTKD.UnitTests/`** — Kiểm thử đơn vị (Unit Test) tầng nghiệp vụ (`Services`):
   - Sử dụng các repository giả lập trong bộ nhớ (`tests/QTKD.UnitTests/Fakes/InMemoryRepositories.cs`), không phụ thuộc database thật.
   - Kiểm thử đầy đủ các quy tắc **CTR-01, CTR-02, CTR-03** (mỗi rule đều có cả trường hợp hợp lệ và trường hợp vi phạm), cùng validation của `CustomerService` và `PriceListService`.
2. **`tests/QTKD.IntegrationTests/`** — Kiểm thử tích hợp (Integration Test) HTTP API + Database:
   - Sử dụng `WebApplicationFactory<Program>` (`QtkdWebApplicationFactory`) với **database kiểm thử riêng biệt** (SQLite in-memory `DataSource=:memory:`), hoàn toàn tách biệt khỏi PostgreSQL `qtkd_db` chứa dữ liệu phát triển.
   - Kiểm tra đồng thời **HTTP Status Code**, **nội dung JSON trả về** (`ContractResponseDto`, `CustomerResponseDto`, `ProblemDetails` RFC 7807) và **dữ liệu thực tế trong database** sau khi gọi API (qua `GET` và `QtkdDbContext`).

---

## 2. Kết quả chạy `dotnet test` (Bước 5.4)

| Project | Tổng số test | Passed | Failed | Skipped | File TRX minh chứng |
| :--- | :---: | :---: | :---: | :---: | :--- |
| `QTKD.UnitTests` | 19 | 19 | 0 | 0 | `docs/test-results/unit-tests.trx` |
| `QTKD.IntegrationTests` | 9 | 9 | 0 | 0 | `docs/test-results/integration-tests.trx` |
| **Tổng cộng** | **28** | **28** | **0** | **0** | |

Lệnh chạy:
```bash
dotnet test tests/QTKD.UnitTests/QTKD.UnitTests.csproj --logger "trx;LogFileName=unit-tests.trx" --results-directory docs/test-results
dotnet test tests/QTKD.IntegrationTests/QTKD.IntegrationTests.csproj --logger "trx;LogFileName=integration-tests.trx" --results-directory docs/test-results
```

---

## 3. Bảng kiểm thử tối thiểu TC01–TC08

Tất cả 8 test case tối thiểu (TC01–TC08) cùng luồng demo end-to-end Tuần 06 (`Công ty Minh Phát` → `HD-2026-018`) đều đã được **tự động hóa hoàn toàn** trong `QTKD.IntegrationTests`:

| Mã TC | Dữ liệu / Thao tác | Kết quả mong đợi | Trạng thái | Hình thức | Test method tương ứng |
| :--- | :--- | :--- | :---: | :--- | :--- |
| **TC01** | Tạo Customer hợp lệ | Tạo được (`201 Created`) và đọc lại từ DB (`200 OK`) | **Pass** | Tự động (xUnit) | `TC01_CreateValidCustomer_Returns201AndPersistsInDatabase` |
| **TC02** | Tạo Customer thiếu thông tin bắt buộc (`Name` rỗng) | Bị từ chối (`400 Bad Request`); có thông báo lỗi (`CUSTOMER_NAME_REQUIRED`) | **Pass** | Tự động (xUnit) | `TC02_CreateCustomerMissingRequiredName_Returns400WithErrorMessage` |
| **TC03** | Sửa Contract ở trạng thái `Draft` | Thành công (`200 OK`) khi dữ liệu hợp lệ và lưu vào DB | **Pass** | Tự động (xUnit) | `TC03_UpdateContractInDraft_SucceedsAndPersistsChanges` |
| **TC04** | Sửa Contract ở trạng thái `PendingApproval` | Bị từ chối (`409 Conflict`, `CTR-01`); dữ liệu DB giữ nguyên | **Pass** | Tự động (xUnit) | `TC04_UpdateContractInPendingApproval_Returns409AndPreservesData` |
| **TC05** | Submit Contract thiếu điều kiện `CTR-02` | Bị từ chối (`400 Bad Request`, `CTR-02`); trạng thái vẫn là `Draft` | **Pass** | Tự động (xUnit) | `TC05_SubmitContractMissingCtr02Condition_Returns400AndRemainsDraft` |
| **TC06** | Submit Contract hợp lệ | Chuyển sang `PendingApproval` (`200 OK`) và ghi nhận `SubmittedAt` trong DB | **Pass** | Tự động (xUnit) | `TC06_SubmitValidContract_TransitionsToPendingApprovalAndPersists` |
| **TC07** | Thử chuyển `Draft` thẳng sang `Approved` (khi tạo hoặc sửa) | Bị từ chối (`400 Bad Request`, `CTR-03`); trạng thái giữ nguyên `Draft` | **Pass** | Tự động (xUnit) | `TC07_AttemptDirectDraftToApproved_Returns400AndDoesNotChangeStatus` |
| **TC08** | Submit lặp lại cùng một Contract đang `PendingApproval` | Bị từ chối (`409 Conflict`, `ALREADY_SUBMITTED`); không tạo xử lý trùng | **Pass** | Tự động (xUnit) | `TC08_SubmitSameContractTwice_SecondRequestReturns409WithoutDuplicateEffect` |

Bổ sung luồng demo Tuần 06 tự động hóa:
- `EndToEnd_Week6DemoFlow_MinhPhat_HD2026018_FailThenFixThenSubmit`: **Pass** — chạy trọn vẹn chuỗi: tạo `Công ty Minh Phát` → tạo `HD-2026-018` (`Draft` thiếu dữ liệu) → submit thất bại (`400 CTR-02`) → cập nhật đủ thông tin → submit thành công (`200 PendingApproval`) → đọc lại DB xác nhận trạng thái.

---

## 4. Ghi nhận vấn đề phát hiện & các tình huống đã thử

### 4.1. Vấn đề phát hiện khi tích hợp kiểm thử
- **Khả năng truy cập `Program` từ project Integration Test**:
  - **Cách tái hiện**: Khi tạo `QtkdWebApplicationFactory : WebApplicationFactory<Program>` trong `QTKD.IntegrationTests`, trình biên dịch không thể tham chiếu lớp `Program` vì file `src/QTKD.Api/Program.cs` dùng top-level statements nên lớp `Program` mặc định có phạm vi `internal`.
  - **Nguyên nhân**: Thiếu khai báo `public partial class Program;` trong `src/QTKD.Api/Program.cs` (hoặc `InternalsVisibleTo`).
  - **Khắc phục**: Đã bổ sung `public partial class Program;` ở cuối `src/QTKD.Api/Program.cs`.

### 4.2. Các tình huống nghiệp vụ đã kiểm thử (Unit Test + Integration Test)
- **CTR-01**: Cho phép sửa ở `Draft` và `Revision Requested`; từ chối (`409 Conflict`) khi ở `PendingApproval`, `Approved`, `Rejected` và giữ nguyên dữ liệu cũ.
- **CTR-02**: Từ chối (`400 Bad Request`) khi thiếu `ContentSummary`, thiếu `AttachmentPath`, `TotalValue <= 0`, `Customer` không `Active`, hoặc `StartDate >= EndDate`; hợp đồng giữ nguyên `Draft`.
- **CTR-03**: Từ chối (`400 Bad Request`) khi truyền thẳng `Status = "Approved"` lúc tạo hoặc cập nhật hợp đồng; submit hợp lệ chỉ chuyển sang `PendingApproval`.
- **Idempotency khi submit**: Gửi lại hợp đồng đã `PendingApproval` trả về `409 Conflict` (`ALREADY_SUBMITTED`) và giữ nguyên `SubmittedAt` ban đầu.
- **Customer & Pricing**: Từ chối Customer thiếu `Name` hoặc `Email` sai định dạng; từ chối `PriceItem` có `UnitPrice <= 0` hoặc trùng `ServiceCode` trong cùng `PriceList`.

### 4.3. Giới hạn còn tồn tại (theo phạm vi Phase 2)
- Chưa xây dựng các trạng thái phê duyệt tiếp theo (`Approve`, `Reject`, `Request Revision`) và phân quyền người duyệt (nằm ngoài phạm vi bắt buộc của Tuần 05–07).

---

## 5. Quy trình demo cuối (Clone → Cấu hình → Migration → Chạy API → Chạy Test)

```bash
# 1. Clone repository và vào thư mục dự án
git clone <repo-url>
cd ptudhd

# 2. Cấu hình chuỗi kết nối PostgreSQL (nếu DB yêu cầu mật khẩu)
dotnet user-secrets init --project src/QTKD.Api
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=qtkd_db;Username=postgres;Password=YOUR_PASSWORD" --project src/QTKD.Api

# 3. Chạy migration & khởi tạo dữ liệu mẫu
dotnet ef database update --project src/QTKD.Api

# 4. Chạy API
dotnet run --project src/QTKD.Api

# 5. Chạy toàn bộ bộ kiểm thử tự động (Unit Test + Integration Test)
dotnet test QTKD.slnx
```
