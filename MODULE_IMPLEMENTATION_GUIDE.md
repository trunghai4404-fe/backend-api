# Quy Trình Hoàn Thành 1 Module (Clean Architecture)

Tài liệu này chuẩn hóa cách bạn làm 1 module mới trong codebase hiện tại:

- `Backend.Domain`
- `Backend.Application`
- `Backend.Infrastructure`
- `Backend.Api`

Ví dụ minh họa: module `Station` (bảng `stations`).

## 1) Đầu vào bắt buộc

Trước khi code, chốt rõ:

- Bảng/enum từ database dictionary
- Danh sách endpoint cần có
- Role truy cập cho từng endpoint
- Business rule quan trọng (validate, soft delete, ownership, state machine)

Ví dụ `stations`:

- Các cột: `id`, `name`, `address`, `lat`, `lng`, `status`, `created_at`, `updated_at`
- Enum: `station_status = ACTIVE, INACTIVE`
- API:
  - `GET /api/v1/stations`
  - `GET /api/v1/stations/{id}`
  - `POST /api/v1/admin/stations`
  - `PUT /api/v1/admin/stations/{id}`
  - `PUT /api/v1/admin/stations/{id}/status`
  - `DELETE /api/v1/admin/stations/{id}` (soft delete)

## 2) Thứ tự code chuẩn (khuyến nghị)

Làm theo thứ tự này để tránh thiếu wiring:

1. Domain Enum + Entity
2. EF Configuration + DbContext
3. Application DTO + Interface
4. Infrastructure Repository
5. Application Service
6. API Controller
7. DI registration trong `Program.cs`
8. Migration + chạy test API

## 3) Checklist chi tiết theo layer

## 3.1 Domain

- Tạo enum nếu bảng có cột enum
- Tạo entity map đúng kiểu dữ liệu
- Nếu cần auto audit fields thì cho entity kế thừa `BaseEntity`

Ví dụ:

- `StationStatus`: [StationStatus.cs](/d:/LENOVO/Documents/DoAnTotNghiep/src/backend/src/Backend.Domain/Enums/StationStatus.cs:3)
- `Station`: [Station.cs](/d:/LENOVO/Documents/DoAnTotNghiep/src/backend/src/Backend.Domain/Entities/Station.cs:6)

## 3.2 Infrastructure Persistence

- Tạo `IEntityTypeConfiguration<T>`:
  - map tên bảng
  - map tên cột
  - map precision/maxlength/isRequired
- Thêm `DbSet<T>` vào `AppDbContext`
- Đăng ký `HasPostgresEnum<TEnum>()` nếu dùng enum Postgres

Ví dụ:

- Config: [StationConfig.cs](/d:/LENOVO/Documents/DoAnTotNghiep/src/backend/src/Backend.Infrastructure/Persistence/Configurations/StationConfig.cs:7)
- DbContext: [AppDbContext.cs](/d:/LENOVO/Documents/DoAnTotNghiep/src/backend/src/Backend.Infrastructure/Persistence/AppDbContext.cs:16)

## 3.3 Application DTO + Interface

- DTO request/response tách biệt rõ:
  - create
  - update
  - update status
  - list item/detail item
  - paging result
- Interface repository đặt trong `Application/Interfaces`

Ví dụ:

- DTO: [StationDtos.cs](/d:/LENOVO/Documents/DoAnTotNghiep/src/backend/src/Backend.Application/DTOs/Stations/StationDtos.cs:3)
- Interface: [IStationRepository.cs](/d:/LENOVO/Documents/DoAnTotNghiep/src/backend/src/Backend.Application/Interfaces/IStationRepository.cs:6)

## 3.4 Infrastructure Repository

- Implement interface bằng EF Core query
- Xử lý paging/filter tại repository
- `SaveChangesAsync` để service gọi commit

Ví dụ:

- [StationRepository.cs](/d:/LENOVO/Documents/DoAnTotNghiep/src/backend/src/Backend.Infrastructure/Repositories/StationRepository.cs:9)

## 3.5 Application Service

Service xử lý business rule:

- parse/validate input
- gọi repository
- mapping entity -> response dto
- throw exception khi vi phạm rule

Ví dụ các hàm chính:

- `ListAsync`: filter + paging + map dto
- `GetByIdAsync`: not found check
- `CreateAsync`: validate + create entity
- `UpdateAsync`: update có điều kiện
- `UpdateStatusAsync`: parse enum status
- `SoftDeleteAsync`: set `INACTIVE`

File: [StationService.cs](/d:/LENOVO/Documents/DoAnTotNghiep/src/backend/src/Backend.Application/Services/StationService.cs:8)

## 3.6 API Controller

- Controller public cho read-only endpoint
- Controller admin có `[Authorize(Roles = ...)]`
- response theo envelope chung `success/data`

Ví dụ:

- Public controller: [StationsController.cs](/d:/LENOVO/Documents/DoAnTotNghiep/src/backend/src/Backend.Api/Controllers/StationsController.cs:7)
- Admin controller: [AdminStationsController.cs](/d:/LENOVO/Documents/DoAnTotNghiep/src/backend/src/Backend.Api/Controllers/AdminStationsController.cs:9)

## 3.7 DI registration

Đăng ký service và repository trong `Program.cs`:

- `AddScoped<StationService>()`
- `AddScoped<IStationRepository, StationRepository>()`

Ví dụ: [Program.cs](/d:/LENOVO/Documents/DoAnTotNghiep/src/backend/src/Backend.Api/Program.cs:56)

## 3.8 Migration + Verify

Sau khi xong code:

1. Tạo migration
2. Update database
3. Test endpoint qua Swagger/Postman
4. Test role `ADMIN/OPERATOR/USER`
5. Test case lỗi (invalid status, not found, page/pageSize bất thường)

Gợi ý lệnh:

```powershell
dotnet ef migrations add AddStationModule `
  --project src/Backend.Infrastructure/Backend.Infrastructure.csproj `
  --startup-project src/Backend.Api/Backend.Api.csproj `
  --context AppDbContext

dotnet ef database update `
  --project src/Backend.Infrastructure/Backend.Infrastructure.csproj `
  --startup-project src/Backend.Api/Backend.Api.csproj `
  --context AppDbContext
```

## 4) Mẫu copy nhanh cho module tiếp theo

Khi làm module mới (ví dụ `Charger`), lặp lại 8 bước trên:

1. `Domain/Enums/ChargerStatus.cs` + `Domain/Entities/Charger.cs`
2. `Infrastructure/Persistence/Configurations/ChargerConfig.cs`
3. `AppDbContext`: `DbSet<Charger>` + `HasPostgresEnum<ChargerStatus>()`
4. `Application/DTOs/Chargers/*.cs`
5. `Application/Interfaces/IChargerRepository.cs`
6. `Infrastructure/Repositories/ChargerRepository.cs`
7. `Application/Services/ChargerService.cs`
8. `Api/Controllers/ChargersController.cs` + `AdminChargersController.cs`
9. `Program.cs` thêm DI
10. migration + test

## 5) Tiêu chí Done cho 1 module

Module được coi là xong khi:

- Có đủ endpoint theo scope
- Có đầy đủ map DB (entity + config + migration)
- Qua được happy path + error path
- Đúng role authorization
- Không hard-code business rule trong controller (rule nằm ở service)
