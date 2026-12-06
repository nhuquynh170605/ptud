# Tài liệu API & Quy tắc nghiệp vụ — Tuần 06 (QTKD Phase 2)

Tài liệu này tổng hợp đặc tả **US03 (Gửi hợp đồng trình duyệt)**, các quy tắc **CTR-01, CTR-02, CTR-03**, chuẩn phản hồi API, danh sách endpoint kèm Request/Response mẫu và bảng đối chiếu mã nguồn cho Tuần 06.

---

## 1. Đặc tả US03 — Gửi hợp đồng trình duyệt & Giả định

### 1.1. Điều kiện gửi hợp đồng (Acceptance Criteria)
Một hợp đồng chỉ được phép gửi trình duyệt (`POST /api/contracts/{id}/submit`) khi thỏa mãn **tất cả** điều kiện sau:
1. Hợp đồng tồn tại trong hệ thống.
2. Trạng thái hiện tại của hợp đồng là `Draft` hoặc `Revision Requested`.
3. Khách hàng (`Customer`) được tham chiếu tồn tại và đang ở trạng thái `Active`.
4. Ngày hiệu lực hợp lệ: `StartDate` và `EndDate` khác giá trị mặc định và `StartDate < EndDate`.
5. Nội dung và tài liệu bắt buộc hợp lệ (**CTR-02**):
   - `ContentSummary` không rỗng.
   - `AttachmentPath` không rỗng.
   - `TotalValue > 0`.

### 1.2. Chuyển đổi trạng thái (Trước / Sau)
- **Trạng thái trước khi gửi**: `Draft` (hoặc `Revision Requested`).
- **Trạng thái sau khi gửi thành công**: `PendingApproval`, đồng thời ghi nhận `SubmittedAt = DateTime.UtcNow`.
- **Không cho phép**: Chuyển thẳng từ `Draft` sang `Approved` (**CTR-03**).

### 1.3. Các trường hợp phải từ chối
| Trường hợp | HTTP Status | `errorCode` | Dữ liệu Contract |
| :--- | :--- | :--- | :--- |
| Không tìm thấy Contract theo `id` | `404 Not Found` | - | Không đổi |
| Thiếu `ContentSummary`, `AttachmentPath`, `TotalValue <= 0`, ngày hiệu lực sai hoặc Customer không `Active` | `400 Bad Request` | `CTR-02` | Giữ nguyên trạng thái `Draft` |
| Gửi lại hợp đồng đã ở `PendingApproval` (gửi 2 lần) | `409 Conflict` | `ALREADY_SUBMITTED` | Không đổi, không tạo xử lý trùng |
| Gửi hợp đồng ở trạng thái khác (`Approved`, `Rejected`, ...) | `409 Conflict` | `INVALID_CONTRACT_STATUS` | Không đổi |
| Sửa hợp đồng đang ở `PendingApproval` hoặc `Approved` | `409 Conflict` | `CTR-01` | Giữ nguyên dữ liệu cũ |
| Tạo hoặc sửa hợp đồng truyền thẳng `Status = "Approved"` | `400 Bad Request` | `CTR-03` | Từ chối lưu |

### 1.4. Giả định & Giới hạn của phiên bản hiện tại
- **Giả định nội dung/tệp bắt buộc (CTR-02)**: Do tài liệu Phase 1 không quy định danh sách loại tệp chi tiết trong repository hiện tại, bản demo giả định hợp đồng cần có tối thiểu `ContentSummary` (tóm tắt nội dung), `AttachmentPath` (đường dẫn tệp dự thảo hợp đồng) và `TotalValue > 0`. Phần danh mục tệp đính kèm chi tiết (ví dụ: bản scan ĐKKD, phụ lục báo giá) cần được xác nhận lại ở giai đoạn hoàn thiện nghiệp vụ.
- **Mô phỏng gửi trình duyệt & Giới hạn**: Endpoint `POST /api/contracts/{id}/submit` mô phỏng thao tác gửi bằng cách kiểm tra toàn bộ quy tắc nghiệp vụ, chuyển trạng thái sang `PendingApproval` và lưu mốc `SubmittedAt`. Phiên bản Tuần 06 chưa xây dựng luồng phê duyệt tiếp theo (`Approve` / `Reject` / `Request Revision`), chưa phân quyền người duyệt và chưa gửi thông báo/email.

---

## 2. Quy chuẩn phản hồi API

- **Thành công**:
  - `200 OK`: Trả về DTO đơn lẻ (`CustomerResponseDto`, `ContractResponseDto`, `PriceListDetailResponseDto`) hoặc danh sách DTO (`IReadOnlyList<...>`).
  - `201 Created`: Trả về DTO vừa tạo kèm header `Location`.
- **Thất bại**: Trả về chuẩn **RFC 7807 `ProblemDetails`** (`Content-Type: application/problem+json`) thông qua `GlobalExceptionHandlingMiddleware`:
  ```json
  {
    "title": "Business Rule Violation",
    "status": 400,
    "detail": "Contract AttachmentPath is required before submitting for approval (CTR-02).",
    "instance": "/api/contracts/2/submit",
    "errorCode": "CTR-02"
  }
  ```

---

## 3. Danh sách API và Request/Response mẫu

### 3.1. Customer (`/api/customers`)
- `GET /api/customers` — Lấy danh sách khách hàng.
- `GET /api/customers/{id}` — Lấy chi tiết khách hàng.
- `POST /api/customers` — Tạo khách hàng mới.
- `PUT /api/customers/{id}` — Cập nhật thông tin khách hàng.

**Mẫu `POST /api/customers`:**
- Request:
  ```json
  {
    "name": "Công ty Minh Phát",
    "taxCode": "0311223344",
    "email": "contact@minhphat.vn",
    "phone": "0283999888",
    "address": "789 Điện Biên Phủ, TP.HCM"
  }
  ```
- Response (`201 Created`):
  ```json
  {
    "id": 3,
    "name": "Công ty Minh Phát",
    "taxCode": "0311223344",
    "email": "contact@minhphat.vn",
    "phone": "0283999888",
    "address": "789 Điện Biên Phủ, TP.HCM",
    "status": "Active",
    "createdAt": "2026-12-06T07:40:00Z"
  }
  ```

### 3.2. Contract (`/api/contracts`)
- `GET /api/contracts` — Lấy danh sách hợp đồng.
- `GET /api/contracts/{id}` — Lấy chi tiết hợp đồng.
- `POST /api/contracts` — Tạo hợp đồng mới (mặc định `Draft`).
- `PUT /api/contracts/{id}` — Cập nhật hợp đồng (chỉ khi `Draft` hoặc `Revision Requested`).
- `POST /api/contracts/{id}/submit` — Gửi hợp đồng trình duyệt (US03).

**Mẫu `POST /api/contracts` (tạo Draft còn thiếu thông tin):**
- Request:
  ```json
  {
    "contractNo": "HD-2026-018",
    "customerId": 3,
    "startDate": "2026-12-10T00:00:00Z",
    "endDate": "2027-12-10T00:00:00Z",
    "contentSummary": null,
    "attachmentPath": null,
    "totalValue": 0
  }
  ```
- Response (`201 Created`): `status` là `"Draft"`, `submittedAt` là `null`.

**Mẫu `POST /api/contracts/{id}/submit` khi thiếu dữ liệu (thất bại):**
- Response (`400 Bad Request`):
  ```json
  {
    "title": "Business Rule Violation",
    "status": 400,
    "detail": "Contract ContentSummary is required before submitting for approval (CTR-02).",
    "instance": "/api/contracts/2/submit",
    "errorCode": "CTR-02"
  }
  ```

**Mẫu `POST /api/contracts/{id}/submit` sau khi bổ sung đủ dữ liệu (thành công):**
- Response (`200 OK`):
  ```json
  {
    "id": 2,
    "contractNo": "HD-2026-018",
    "customerId": 3,
    "customerName": "Công ty Minh Phát",
    "startDate": "2026-12-10T00:00:00Z",
    "endDate": "2027-12-10T00:00:00Z",
    "status": "PendingApproval",
    "contentSummary": "Hợp đồng dịch vụ phần mềm QTKD cho Công ty Minh Phát",
    "attachmentPath": "/docs/contracts/hd-2026-018.pdf",
    "totalValue": 120000000,
    "createdAt": "2026-12-06T07:40:10Z",
    "submittedAt": "2026-12-06T07:41:00Z"
  }
  ```

### 3.3. Pricing (`/api/pricelists`)
- `GET /api/pricelists` — Xem danh sách bảng giá.
- `GET /api/pricelists/{id}` — Xem chi tiết bảng giá kèm danh sách `PriceItem`.
- `POST /api/pricelists` — Tạo bảng giá mới.
- `GET /api/pricelists/{priceListId}/items` — Xem các `PriceItem` của bảng giá.
- `POST /api/pricelists/{priceListId}/items` — Thêm `PriceItem` vào bảng giá (kiểm tra `UnitPrice > 0`, `PriceList` tồn tại, không trùng `ServiceCode`).

**Mẫu `POST /api/pricelists/{priceListId}/items`:**
- Request:
  ```json
  {
    "serviceCode": "SRV-TRAINING-01",
    "serviceName": "Đào tạo sử dụng hệ thống QTKD",
    "unitPrice": 8000000,
    "unit": "Khóa"
  }
  ```
- Response (`201 Created`):
  ```json
  {
    "id": 3,
    "priceListId": 1,
    "serviceCode": "SRV-TRAINING-01",
    "serviceName": "Đào tạo sử dụng hệ thống QTKD",
    "unitPrice": 8000000,
    "unit": "Khóa"
  }
  ```

---

## 4. Bảng đối chiếu US03 / CTR-01–03 với mã nguồn

| Quy tắc / Yêu cầu | Ý nghĩa | File & Method xử lý | Cách kiểm tra |
| :--- | :--- | :--- | :--- |
| **CTR-01** | Chỉ cho sửa hợp đồng ở `Draft` hoặc `Revision Requested` | `src/QTKD.Api/Services/ContractService.cs` — `UpdateAsync` (kiểm tra `ContractStatuses.Editable.Contains(contract.Status)`) | Gọi `PUT /api/contracts/{id}` khi hợp đồng đang ở `PendingApproval` → trả `409 Conflict` (`errorCode: "CTR-01"`), dữ liệu không đổi |
| **CTR-02** | Chỉ gửi khi Customer `Active`, ngày hiệu lực (`StartDate < EndDate`), `ContentSummary`, `AttachmentPath` và `TotalValue > 0` hợp lệ | `src/QTKD.Api/Services/ContractService.cs` — `SubmitAsync` | Gọi `POST /api/contracts/{id}/submit` khi thiếu `ContentSummary`/`AttachmentPath`/`TotalValue <= 0` → trả `400 Bad Request` (`errorCode: "CTR-02"`), giữ nguyên `Draft` |
| **CTR-03** | Không được chuyển `Draft` thẳng sang `Approved`; submit hợp lệ chỉ chuyển sang `PendingApproval` | `src/QTKD.Api/Services/ContractService.cs` — `CreateAsync`, `UpdateAsync`, `SubmitAsync` | Tạo/sửa truyền `status: "Approved"` → trả `400 Bad Request` (`errorCode: "CTR-03"`). Submit hợp lệ → chuyển sang `PendingApproval` |
| **US03 (Idempotency)** | Thử gửi cùng một hợp đồng hai lần không được tạo thêm xử lý trùng | `src/QTKD.Api/Services/ContractService.cs` — `SubmitAsync` (kiểm tra `PendingApproval`) | Gọi `POST /api/contracts/{id}/submit` lần 2 → trả `409 Conflict` (`errorCode: "ALREADY_SUBMITTED"`), `SubmittedAt` giữ nguyên |
| **Customer & Pricing Rules** | Tên/trường bắt buộc; Customer tham chiếu phải `Active`; `UnitPrice > 0`; liên kết `PriceItem–PriceList` đúng | `CustomerService.cs`, `PriceListService.cs` | Tạo Customer thiếu `Name` → `400`; thêm `PriceItem` có `UnitPrice <= 0` → `400`; thêm vào `PriceList` không tồn tại → `404` |
