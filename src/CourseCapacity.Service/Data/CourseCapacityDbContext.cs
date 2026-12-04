using CourseCapacity.Service.Models;
using Microsoft.EntityFrameworkCore;

namespace CourseCapacity.Service.Data;

public sealed class CourseCapacityDbContext(DbContextOptions<CourseCapacityDbContext> options)
    : DbContext(options)
{
    public DbSet<CourseSection> CourseSections => Set<CourseSection>();

    public DbSet<CourseSectionRegistration> CourseSectionRegistrations => Set<CourseSectionRegistration>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<CourseSection>();

        entity.ToTable("CourseSections", table =>
        {
            table.HasCheckConstraint("CK_CourseSections_Credits_Positive", "[Credits] > 0");
            table.HasCheckConstraint("CK_CourseSections_Capacity_Positive", "[Capacity] > 0");
            table.HasCheckConstraint("CK_CourseSections_EnrolledCount_NonNegative", "[EnrolledCount] >= 0");
            table.HasCheckConstraint("CK_CourseSections_EnrolledCount_WithinCapacity", "[EnrolledCount] <= [Capacity]");
        });

        entity.HasKey(course => course.Id);
        entity.Property(course => course.SectionCode).IsRequired().HasMaxLength(30);
        entity.Property(course => course.CourseCode).IsRequired().HasMaxLength(20);
        entity.Property(course => course.CourseName).IsRequired().HasMaxLength(200);
        entity.Property(course => course.Lecturer).IsRequired().HasMaxLength(100);
        entity.Property(course => course.Semester).IsRequired().HasMaxLength(20);
        entity.Ignore(course => course.AvailableSeats);
        entity.HasIndex(course => course.SectionCode).IsUnique();
        entity.HasData(CourseSectionSeed.Sections);

        var registration = modelBuilder.Entity<CourseSectionRegistration>();
        registration.ToTable("CourseSectionRegistrations");
        registration.HasKey(item => item.Id);
        registration.Property(item => item.StudentCode).IsRequired().HasMaxLength(30);
        registration.HasIndex(item => item.StudentCode);
        registration
            .HasIndex(item => new { item.CourseSectionId, item.StudentCode })
            .IsUnique();
        registration
            .HasOne(item => item.CourseSection)
            .WithMany(course => course.Registrations)
            .HasForeignKey(item => item.CourseSectionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
