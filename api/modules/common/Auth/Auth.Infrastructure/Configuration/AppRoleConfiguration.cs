using Auth.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Setup.Infrastructure.Persistence;

namespace Auth.Infrastructure.Configuration;

public sealed class AppRoleConfiguration : BaseEntityConfiguration<AppRole>
{
    protected override void ConfigureEntity(EntityTypeBuilder<AppRole> builder)
    {
        builder.ToTable("roles", "auth");

        builder.Property(r => r.Name).HasMaxLength(100).IsRequired();
        builder.Property(r => r.Description).HasMaxLength(500);
        builder.Property(r => r.CreatedBy);

        builder.HasIndex(r => r.Name).IsUnique().HasFilter("\"IsActive\" = TRUE");

        builder
            .HasMany(r => r.Permissions)
            .WithOne()
            .HasForeignKey(p => p.RoleId)
            .OnDelete(DeleteBehavior.Cascade);

        builder
            .Navigation(r => r.Permissions)
            .HasField("_permissions")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
