using ClinicApp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClinicApp.Data.Configurations;

public class VisitConfiguration : IEntityTypeConfiguration<Visit>
{
    public void Configure(EntityTypeBuilder<Visit> builder)
    {
        builder.ToTable("Visits");
        builder.HasKey(v => v.Id);

        builder.Property(v => v.Complaints).HasMaxLength(2048);
        builder.Property(v => v.Diagnosis).IsRequired().HasMaxLength(2048);
        builder.Property(v => v.Prescription).HasMaxLength(4096);
        builder.Property(v => v.Recommendations).HasMaxLength(4096);

        builder.HasOne(v => v.Appointment)
               .WithOne(a => a.Visit)
               .HasForeignKey<Visit>(v => v.AppointmentId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(v => v.Patient)
               .WithMany(p => p.Visits)
               .HasForeignKey(v => v.PatientId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(v => v.Doctor)
               .WithMany(d => d.Visits)
               .HasForeignKey(v => v.DoctorId)
               .OnDelete(DeleteBehavior.Restrict);
    }
}
