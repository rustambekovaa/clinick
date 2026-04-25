using ClinicApp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClinicApp.Data.Configurations;

public class DoctorConfiguration : IEntityTypeConfiguration<Doctor>
{
    public void Configure(EntityTypeBuilder<Doctor> builder)
    {
        builder.ToTable("Doctors");
        builder.HasKey(d => d.Id);

        builder.Property(d => d.LastName).IsRequired().HasMaxLength(100);
        builder.Property(d => d.FirstName).IsRequired().HasMaxLength(100);
        builder.Property(d => d.MiddleName).HasMaxLength(100);
        builder.Property(d => d.Specialization).IsRequired().HasMaxLength(128);
        builder.Property(d => d.Phone).HasMaxLength(32);
        builder.Property(d => d.Cabinet).HasMaxLength(16);
        builder.Ignore(d => d.FullName);
    }
}
