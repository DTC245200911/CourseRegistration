# Course Registration

Đồ án hệ thống đăng ký học phần thời gian thực. Phiên bản hiện tại chỉ thực hiện **Tuần 1: tra cứu danh sách lớp học phần và số chỗ còn lại**.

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

`CourseCapacity.Service` là service duy nhất sở hữu dữ liệu lớp học phần và sức chứa. `Registration.Api` không tham chiếu project service, không kết nối SQLite; dữ liệu được lấy qua gRPC. REST DTO và message protobuf là các kiểu riêng.

## Chức năng hiện có

- `GET /courses`: trả danh sách lớp học phần theo mã học phần rồi mã lớp. Không có dữ liệu thì trả `[]`.
- `GET /courses/{id}`: tra cứu một lớp theo ID.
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

API không cài Swagger/OpenAPI UI; dùng Postman gọi trực tiếp `http://localhost:5100/courses` và `http://localhost:5100/courses/{id}`.

Database được lưu tại `src/CourseCapacity.Service/Data/course-capacity.db`. Ứng dụng giải quyết đường dẫn tương đối theo `ContentRootPath`; EF design-time factory cũng tìm project root từ assembly, nên lệnh không phụ thuộc thư mục hiện tại. SQLite database và file wal/shm bị bỏ qua bởi `.gitignore`; source, migration và snapshot vẫn là mã được quản lý.

## Request mẫu

Các request có thể mở trong VS Code bằng REST Client: [docs/requests.http](./docs/requests.http).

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
| `NotFound` — không có lớp học phần | 404 |
| `Unavailable` — Course Capacity Service không kết nối được | 503 |
| `DeadlineExceeded` — quá thời gian chờ | 504 |
| Các lỗi gRPC khác | 502 |

Mỗi lời gọi gRPC có deadline cấu hình trong `appsettings.json` (mặc định 3 giây). Hủy request HTTP sẽ truyền cancellation token xuống lời gọi gRPC và không bị log như lỗi hệ thống.

## Lộ trình 8 tuần

Chỉ Tuần 1 được triển khai trong workspace hiện tại. Không tạo code khung hoặc endpoint cho các tuần sau.

| Tuần | Chức năng dự kiến | Commit message gợi ý |
| ---: | --- | --- |
| 1 | Tra cứu danh sách lớp học phần và số chỗ còn lại | `feat: tra cuu lop hoc phan va so cho con lai` |
| 2 | Đăng ký hoặc hủy đăng ký lớp học phần | `feat: dang ky va huy dang ky hoc phan` |
| 3 | Ngăn đăng ký trùng, từ chối khi lớp đủ chỗ | `feat: chan dang ky trung va lop day` |
| 4 | Hoàn thiện gRPC kiểm tra và cập nhật sức chứa | `feat: hoan thien grpc quan ly suc chua` |
| 5 | Phát `RegistrationCreated` / `RegistrationCancelled` qua RabbitMQ | `feat: phat su kien dang ky qua rabbitmq` |
| 6 | Notification Service gửi số chỗ mới bằng SignalR | `feat: cap nhat so cho thoi gian thuc` |
| 7 | Audit Worker lưu lịch sử thay đổi | `feat: audit worker luu lich su dang ky` |
| 8 | Tra cứu học phần đã đăng ký của sinh viên | `feat: tra cuu hoc phan cua sinh vien` |

## Tiến độ hiện tại

- Đã có hai RPC đọc `ListCourses` và `GetCourse`, hai REST endpoint tương ứng, migration/seed, test service và API.
- Chưa có chức năng đăng ký/hủy, sinh viên, RabbitMQ, SignalR, Notification Service hoặc Audit Worker.
- Lệnh commit gợi ý cho Tuần 1 được ghi trong bảng trên; chưa tạo commit.
