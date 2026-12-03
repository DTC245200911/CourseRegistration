# Course Registration

Đồ án hệ thống đăng ký học phần thời gian thực. Phiên bản hiện tại thực hiện **Tuần 1: tra cứu lớp học phần** và **Tuần 2: đăng ký/hủy đăng ký lớp học phần**.

## Kiến trúc

```text
HTTP client
    |
    v
Registration.Api (REST Controllers)
    |
    | gRPC
    v
CourseCapacity.Service (gRPC + EF Core)
    |
    v
SQLite: Data/course-capacity.db
```

`CourseCapacity.Service` là service duy nhất sở hữu dữ liệu lớp học phần, sức chứa và các lượt đăng ký. `Registration.Api` không tham chiếu project service, không kết nối SQLite; dữ liệu được lấy/cập nhật qua gRPC. REST DTO và message protobuf là các kiểu riêng.

## Chức năng hiện có

- `GET /courses`: trả danh sách lớp học phần theo mã học phần rồi mã lớp. Không có dữ liệu thì trả `[]`.
- `GET /courses/{id}`: tra cứu một lớp theo ID.
- `POST /registrations`: đăng ký một mã sinh viên vào lớp học phần; trả `201 Created` và mã lượt đăng ký.
- `GET /registrations/{id}`: tra cứu lượt đăng ký.
- `DELETE /registrations/{id}`: hủy lượt đăng ký và trả `204 No Content`.
- Lượt đăng ký mới được lưu cùng mã sinh viên; đăng ký lớp đã đầy trả `409 Conflict`. Dữ liệu `EnrolledCount` có sẵn từ seed là số liệu tổng hợp cũ, không có lượt đăng ký cá nhân tương ứng để hủy.
- Tuần 2 chưa kiểm tra sinh viên có tồn tại hay ngăn một sinh viên đăng ký trùng lớp; phần ngăn đăng ký trùng thuộc Tuần 3.
- Số chỗ còn lại được tính trong Course Capacity Service là `Capacity - EnrolledCount`; không được lưu thành cột hoặc cache trong Registration API.
- Sáu bản ghi seed dùng dữ liệu tiếng Việt giả và tên giảng viên giả. Bao gồm lớp chưa có người đăng ký, lớp còn nhiều chỗ, còn đúng một chỗ, đã đầy và hai lớp khác nhau của cùng học phần.
- Database có unique index cho `SectionCode` và check constraint cho số tín chỉ, sức chứa, số lượng đã đăng ký.
- Khi chạy Development, Course Capacity Service tự áp dụng migration.

## Môi trường và package

- .NET SDK 10; target framework `net10.0`.
- EF Core SQLite, EF Core Design, ASP.NET Core MVC Testing và local tool `dotnet-ef`: **10.0.15 stable**.
- gRPC packages: **2.85.0 stable**; Google.Protobuf **3.36.2 stable**.
- xUnit **2.9.3**.

## Restore, build và test

Chạy các lệnh từ thư mục gốc solution:

```powershell
dotnet --version
dotnet tool restore
dotnet restore .\CourseRegistration.slnx
dotnet build .\CourseRegistration.slnx
dotnet test .\CourseRegistration.slnx
```

`dotnet --version` trong workspace phải chọn SDK 10.x. Local `dotnet-ef` được khai báo tại `.config/dotnet-tools.json`.

## Chạy hai service trên Windows PowerShell

Mở hai terminal tại thư mục gốc solution.

Terminal 1 — Course Capacity Service (HTTP/2 không TLS, cổng 5101):

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Development'
dotnet run --project .\src\CourseCapacity.Service\CourseCapacity.Service.csproj
```

Terminal 2 — Registration API (HTTP, cổng 5100):

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Development'
dotnet run --project .\src\Registration.Api\Registration.Api.csproj
```

API không cài Swagger/OpenAPI UI; dùng Postman hoặc `docs/requests.http` gọi trực tiếp các endpoint. Danh sách lớp có tại `http://localhost:5100/courses`; đăng ký/hủy dùng `/registrations`.

Database được lưu tại `src/CourseCapacity.Service/Data/course-capacity.db`. Ứng dụng giải quyết đường dẫn tương đối theo `ContentRootPath`; EF design-time factory cũng tìm project root từ assembly, nên lệnh không phụ thuộc thư mục hiện tại. SQLite database và file wal/shm bị bỏ qua bởi `.gitignore`; source, migration và snapshot vẫn là mã được quản lý.

## Request mẫu

Các request có thể mở trong VS Code bằng REST Client: [docs/requests.http](./docs/requests.http).

Đăng ký một sinh viên:

```http
POST http://localhost:5100/registrations
Content-Type: application/json

{
  "courseSectionId": 1,
  "studentCode": "SV001"
}
```

Response `201 Created` chứa `id` của lượt đăng ký. Dùng ID đó để xem hoặc hủy:

```http
GET http://localhost:5100/registrations/1
DELETE http://localhost:5100/registrations/1
```

Ví dụ thành công:

```http
GET http://localhost:5100/courses/1
```

```json
{
  "id": 1,
  "sectionCode": "INT1001-01",
  "courseCode": "INT1001",
  "courseName": "Nhập môn lập trình",
  "credits": 3,
  "lecturer": "Giảng viên giả A",
  "semester": "2026-2027-1",
  "capacity": 40,
  "enrolledCount": 0,
  "availableSeats": 40
}
```

## Mã lỗi REST

Lỗi được trả dưới dạng `ProblemDetails`, không đưa stack trace hoặc nội dung nội bộ của gRPC ra response.

| Tình huống gRPC | HTTP |
| --- | ---: |
| `InvalidArgument` — ID không hợp lệ | 400 |
| `NotFound` — không có lớp học phần hoặc lượt đăng ký | 404 |
| `ResourceExhausted` — lớp đã đầy | 409 |
| `Unavailable` — Course Capacity Service không kết nối được | 503 |
| `DeadlineExceeded` — quá thời gian chờ | 504 |
| Các lỗi gRPC khác | 502 |

Mỗi lời gọi gRPC có deadline cấu hình trong `appsettings.json` (mặc định 3 giây). Hủy request HTTP sẽ truyền cancellation token xuống lời gọi gRPC và không bị log như lỗi hệ thống.

## Lộ trình 8 tuần


| Tuần | Chức năng dự kiến | Commit message gợi ý |
| ---: | --- | --- |
| 1 | Tra cứu danh sách lớp học phần và số chỗ còn lại | `feat: tra cuu lop hoc phan va so cho con lai` |
| 2 | Đăng ký hoặc hủy đăng ký lớp học phần | `feat: dang ky va huy dang ky hoc phan` |
| 3 | Ngăn đăng ký trùng và hoàn thiện quy tắc xử lý lớp đầy | `feat: chan dang ky trung va lop day` |
| 4 | Hoàn thiện gRPC kiểm tra và cập nhật sức chứa | `feat: hoan thien grpc quan ly suc chua` |
| 5 | Phát `RegistrationCreated` / `RegistrationCancelled` qua RabbitMQ | `feat: phat su kien dang ky qua rabbitmq` |
| 6 | Notification Service gửi số chỗ mới bằng SignalR | `feat: cap nhat so cho thoi gian thuc` |
| 7 | Audit Worker lưu lịch sử thay đổi | `feat: audit worker luu lich su dang ky` |
| 8 | Tra cứu học phần đã đăng ký của sinh viên | `feat: tra cuu hoc phan cua sinh vien` |

## Tiến độ hiện tại

- Đã có tra cứu lớp học phần, đăng ký/hủy đăng ký theo mã sinh viên, migration, test service/API và request mẫu.
- Tuần 2 chưa kiểm tra sinh viên có tồn tại, chưa ngăn đăng ký trùng và chưa có xác thực người dùng.
- Tuần 3-8 chưa triển khai; gồm kiểm tra đăng ký trùng, RabbitMQ, SignalR, Notification Service, Audit Worker và tra cứu theo sinh viên.
- Lệnh commit gợi ý cho Tuần 2 được ghi trong bảng trên; chưa tạo commit.
