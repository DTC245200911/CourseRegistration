using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CourseCapacity.Service.Data.Migrations
{
    /// <inheritdoc />
    public partial class PreventDuplicateSectionRegistrations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Reconcile duplicate records created before duplicate prevention was added.
            migrationBuilder.Sql(
                """
                UPDATE "CourseSections"
                SET "EnrolledCount" = "EnrolledCount" - (
                    SELECT COUNT(*)
                    FROM "CourseSectionRegistrations" AS duplicate
                    WHERE duplicate."CourseSectionId" = "CourseSections"."Id"
                      AND duplicate."Id" <> (
                          SELECT MIN(existing."Id")
                          FROM "CourseSectionRegistrations" AS existing
                          WHERE existing."CourseSectionId" = duplicate."CourseSectionId"
                            AND UPPER(TRIM(existing."StudentCode")) = UPPER(TRIM(duplicate."StudentCode"))
                      )
                );

                DELETE FROM "CourseSectionRegistrations"
                WHERE "Id" <> (
                    SELECT MIN(existing."Id")
                    FROM "CourseSectionRegistrations" AS existing
                    WHERE existing."CourseSectionId" = "CourseSectionRegistrations"."CourseSectionId"
                      AND UPPER(TRIM(existing."StudentCode")) = UPPER(TRIM("CourseSectionRegistrations"."StudentCode"))
                );

                UPDATE "CourseSectionRegistrations"
                SET "StudentCode" = UPPER(TRIM("StudentCode"));
                """);

            migrationBuilder.DropIndex(
                name: "IX_CourseSectionRegistrations_CourseSectionId",
                table: "CourseSectionRegistrations");

            migrationBuilder.CreateIndex(
                name: "IX_CourseSectionRegistrations_CourseSectionId_StudentCode",
                table: "CourseSectionRegistrations",
                columns: new[] { "CourseSectionId", "StudentCode" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_CourseSectionRegistrations_CourseSectionId_StudentCode",
                table: "CourseSectionRegistrations");

            migrationBuilder.CreateIndex(
                name: "IX_CourseSectionRegistrations_CourseSectionId",
                table: "CourseSectionRegistrations",
                column: "CourseSectionId");
        }
    }
}
