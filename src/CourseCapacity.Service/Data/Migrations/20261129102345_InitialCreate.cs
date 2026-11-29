using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace CourseCapacity.Service.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CourseSections",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    SectionCode = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                    CourseCode = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    CourseName = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Credits = table.Column<int>(type: "INTEGER", nullable: false),
                    Lecturer = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Semester = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Capacity = table.Column<int>(type: "INTEGER", nullable: false),
                    EnrolledCount = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CourseSections", x => x.Id);
                    table.CheckConstraint("CK_CourseSections_Capacity_Positive", "[Capacity] > 0");
                    table.CheckConstraint("CK_CourseSections_Credits_Positive", "[Credits] > 0");
                    table.CheckConstraint("CK_CourseSections_EnrolledCount_NonNegative", "[EnrolledCount] >= 0");
                    table.CheckConstraint("CK_CourseSections_EnrolledCount_WithinCapacity", "[EnrolledCount] <= [Capacity]");
                });

            migrationBuilder.InsertData(
                table: "CourseSections",
                columns: new[] { "Id", "Capacity", "CourseCode", "CourseName", "Credits", "EnrolledCount", "Lecturer", "SectionCode", "Semester" },
                values: new object[,]
                {
                    { 1, 40, "INT1001", "Nhập môn lập trình", 3, 0, "Giảng viên giả A", "INT1001-01", "2026-2027-1" },
                    { 2, 45, "INT1001", "Nhập môn lập trình", 3, 20, "Giảng viên giả B", "INT1001-02", "2026-2027-1" },
                    { 3, 30, "DBI2020", "Cơ sở dữ liệu", 3, 29, "Giảng viên giả C", "DBI2020-01", "2026-2027-1" },
                    { 4, 35, "WEB2010", "Phát triển ứng dụng web", 3, 35, "Giảng viên giả D", "WEB2010-01", "2026-2027-1" },
                    { 5, 40, "MTH1010", "Toán rời rạc", 3, 12, "Giảng viên giả E", "MTH1010-01", "2026-2027-1" },
                    { 6, 35, "NET2001", "Lập trình .NET", 4, 6, "Giảng viên giả F", "NET2001-01", "2026-2027-1" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_CourseSections_SectionCode",
                table: "CourseSections",
                column: "SectionCode",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CourseSections");
        }
    }
}
