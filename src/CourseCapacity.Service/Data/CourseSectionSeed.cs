using CourseCapacity.Service.Models;

namespace CourseCapacity.Service.Data;

internal static class CourseSectionSeed
{
    internal static readonly CourseSection[] Sections =
    [
        new()
        {
            Id = 1,
            SectionCode = "INT1001-01",
            CourseCode = "INT1001",
            CourseName = "Nhập môn lập trình",
            Credits = 3,
            Lecturer = "Giảng viên giả A",
            Semester = "2026-2027-1",
            Capacity = 40,
            EnrolledCount = 0
        },
        new()
        {
            Id = 2,
            SectionCode = "INT1001-02",
            CourseCode = "INT1001",
            CourseName = "Nhập môn lập trình",
            Credits = 3,
            Lecturer = "Giảng viên giả B",
            Semester = "2026-2027-1",
            Capacity = 45,
            EnrolledCount = 20
        },
        new()
        {
            Id = 3,
            SectionCode = "DBI2020-01",
            CourseCode = "DBI2020",
            CourseName = "Cơ sở dữ liệu",
            Credits = 3,
            Lecturer = "Giảng viên giả C",
            Semester = "2026-2027-1",
            Capacity = 30,
            EnrolledCount = 29
        },
        new()
        {
            Id = 4,
            SectionCode = "WEB2010-01",
            CourseCode = "WEB2010",
            CourseName = "Phát triển ứng dụng web",
            Credits = 3,
            Lecturer = "Giảng viên giả D",
            Semester = "2026-2027-1",
            Capacity = 35,
            EnrolledCount = 35
        },
        new()
        {
            Id = 5,
            SectionCode = "MTH1010-01",
            CourseCode = "MTH1010",
            CourseName = "Toán rời rạc",
            Credits = 3,
            Lecturer = "Giảng viên giả E",
            Semester = "2026-2027-1",
            Capacity = 40,
            EnrolledCount = 12
        },
        new()
        {
            Id = 6,
            SectionCode = "NET2001-01",
            CourseCode = "NET2001",
            CourseName = "Lập trình .NET",
            Credits = 4,
            Lecturer = "Giảng viên giả F",
            Semester = "2026-2027-1",
            Capacity = 35,
            EnrolledCount = 6
        }
    ];
}
