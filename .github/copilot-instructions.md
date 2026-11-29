# Hướng dẫn ngữ cảnh cho các tuần tiếp theo

## Đề tài và tiến độ

Đề tài là hệ thống đăng ký học phần thời gian thực, triển khai theo tám tuần. Workspace hiện chỉ hoàn thành Tuần 1: tra cứu danh sách lớp học phần và số chỗ còn lại. Chỉ làm đúng chức năng mà người dùng yêu cầu; không triển khai trước tuần tiếp theo, không tạo code khung, endpoint giả hoặc TODO hàng loạt cho chức năng khác.

Không commit hoặc push khi người dùng chưa yêu cầu. Không tự khởi tạo hoặc thay đổi repository Git.

## Kiến trúc hiện tại và đích đến

```text
Student Client -> Registration API -> gRPC -> Course Capacity Service -> SQLite
       ^                 |
       | SignalR         | Registration Event
       +-- Notification Service <- RabbitMQ -> Audit Worker
```

- Course Capacity Service là nơi duy nhất sở hữu dữ liệu lớp học phần và sức chứa.
- Registration API không tham chiếu project Course Capacity Service và không truy cập database của service đó; dữ liệu đi qua gRPC.
- Tuần 1 chưa có database trong Registration API.
- REST controller mỏng; lời gọi gRPC đi qua `ICourseCatalogClient`.
- REST DTO, entity EF và message protobuf là các kiểu riêng.
- Không thêm MediatR, AutoMapper, generic repository hoặc thư viện không cần thiết.

## Công nghệ và quy ước

- .NET 10, target `net10.0`, bật `Nullable` và `ImplicitUsings`.
- Registration API: ASP.NET Core Web API dùng Controllers.
- Course Capacity Service: ASP.NET Core gRPC; local dùng HTTP/2 không TLS trên `http://localhost:5101`.
- Registration API chạy tại `http://localhost:5100`; kiểm thử REST bằng Postman, không cài Swagger/OpenAPI UI.
- EF Core 10 + SQLite, migration; database tại `src/CourseCapacity.Service/Data/course-capacity.db`.
- Database path trong ứng dụng phải được resolve theo `ContentRootPath`. EF design-time factory phải dùng cùng cấu hình và cùng database, không phụ thuộc thư mục chạy lệnh.
- EF Core, `Microsoft.AspNetCore.Mvc.Testing` và `dotnet-ef` dùng stable 10.0.x. Hiện tại đang pin 10.0.15. Các package gRPC, Protobuf và xUnit dùng bản stable tương thích, không tự ép chúng theo phiên bản 10.0.x.
- Test database phải là SQLite in-memory, không dùng EF InMemory provider.
- Giữ dữ liệu seed idempotent; `AvailableSeats = Capacity - EnrolledCount` là giá trị tính, không lưu thành cột.
- Tôn trọng cancellation token. Không trả stack trace hoặc chi tiết nội bộ ra REST.
- Dùng dữ liệu tiếng Việt giả; không dùng thông tin giảng viên thật.

## API tối thiểu của toàn đề tài

```text
GET    /courses
GET    /courses/{id}
POST   /registrations
DELETE /registrations/{id}
GET    /students/{studentId}/registrations
```

Ở trạng thái hiện tại chỉ hai endpoint GET đầu tiên được cài đặt. Giao tiếp gRPC của toàn đề tài sẽ cần thao tác kiểm tra và giữ/trả chỗ; tuần 1 chỉ có `ListCourses` và `GetCourse`.

## Lộ trình

1. Tra cứu danh sách lớp học phần và số chỗ còn lại — **đã hoàn thành**.
2. Đăng ký hoặc hủy đăng ký lớp học phần.
3. Ngăn đăng ký trùng, từ chối khi lớp đủ chỗ.
4. Hoàn thiện gRPC kiểm tra và cập nhật sức chứa: nguyên tử, đồng thời, idempotency, lỗi và timeout.
5. Phát `RegistrationCreated` / `RegistrationCancelled` qua RabbitMQ.
6. Notification Service gửi số chỗ mới bằng SignalR.
7. Audit Worker lưu lịch sử thay đổi.
8. Tra cứu học phần đã đăng ký của sinh viên.

## Quyết định và cảnh báo dữ liệu

- Seed hiện tại có sáu lớp, ID cố định, nhiều trạng thái số chỗ và hai section cho `INT1001`.
- Seed có `EnrolledCount` khác 0 nhưng chưa có bản ghi đăng ký tương ứng. Trước khi làm Tuần 2 phải thống nhất cách xử lý sự không khớp này; không tự tạo bảng đăng ký hoặc dữ liệu sinh viên trong tuần 1.
- `.gitignore` loại bỏ `bin/`, `obj/`, `.vs/`, SQLite `*.db`, `*.db-shm`, `*.db-wal` và file bí mật nhưng không loại bỏ source hoặc `Data/Migrations`.

## Cấu trúc hiện có

```text
src/
  CourseRegistration.Contracts/Protos/course_capacity.proto
  CourseCapacity.Service/
    Data/ (DbContext, seed, migrations và design-time factory)
    Models/CourseSection.cs
    Services/CourseCapacityGrpcService.cs
  Registration.Api/
    Clients/ (ICourseCatalogClient và gRPC implementation)
    Controllers/CoursesController.cs
    Dtos/CourseResponse.cs
    ErrorHandling/GrpcExceptionMiddleware.cs
tests/
  CourseCapacity.Service.Tests/
  Registration.Api.Tests/
docs/requests.http
```
