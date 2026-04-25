using ClinicApp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClinicApp.Data.Configurations;

public class PatientConfiguration : IEntityTypeConfiguration<Patient>
{
    public void Configure(EntityTypeBuilder<Patient> builder)
    {
        builder.ToTable("Patients");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.LastName).IsRequired().HasMaxLength(100);
        builder.Property(p => p.FirstName).IsRequired().HasMaxLength(100);
        builder.Property(p => p.MiddleName).HasMaxLength(100);
        builder.Property(p => p.Phone).IsRequired().HasMaxLength(32);
        builder.Property(p => p.Email).HasMaxLength(128);
        builder.Property(p => p.Address).HasMaxLength(512);
        builder.Property(p => p.PolicyNumber).IsRequired().HasMaxLength(32);
        builder.Property(p => p.Gender).HasConversion<int>();
        builder.Ignore(p => p.FullName);

        builder.HasIndex(p => p.PolicyNumber).IsUnique();
        builder.HasIndex(p => new { p.LastName, p.FirstName });
    }
}
