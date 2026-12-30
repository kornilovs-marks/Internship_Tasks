using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Savanna.API.Persistence.Entities;

namespace Savanna.API.Persistence;

// IdentityDbContext adds the AspNetUsers, AspNetRoles, AspNetUserRoles, AspNetUserClaims, AspNetUserLogins,
// AspNetUserTokens and AspNetRoleClaims tables; the Savanna tables are configured below
public sealed class SavannaDbContext(DbContextOptions<SavannaDbContext> options) : IdentityDbContext<IdentityUser>(options)
{
    public DbSet<GameSave> GameSaves => Set<GameSave>();
    public DbSet<SaveAnimalCount> SaveAnimalCounts => Set<SaveAnimalCount>();

    // SQLite stores dates as text without a time zone; this marks them as UTC again when they are read
    private static readonly ValueConverter<DateTime, DateTime> UtcConverter =
        new(value => value.ToUniversalTime(), value => DateTime.SpecifyKind(value, DateTimeKind.Utc));

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<GameSave>(save =>
        {
            save.ToTable("GameSaves", table =>
                table.HasCheckConstraint("CK_GameSaves_Name_Length", $"length(\"Name\") BETWEEN 1 AND {GameSave.NameMaxLength}"));

            save.HasKey(static entity => entity.Id).HasName("PK_GameSaves");
            save.Property(static entity => entity.Id).ValueGeneratedNever();

            save.Property(static entity => entity.UserId).IsRequired();
            save.Property(static entity => entity.Name).IsRequired().HasMaxLength(GameSave.NameMaxLength);
            save.Property(static entity => entity.StateJson).IsRequired();
            save.Property(static entity => entity.CreatedAt).HasConversion(UtcConverter);
            save.Property(static entity => entity.UpdatedAt).HasConversion(UtcConverter);

            // Saving again under the same name updates that save instead of creating a duplicate
            save.HasIndex(static entity => new { entity.UserId, entity.Name })
                .IsUnique()
                .HasDatabaseName("GameSaves_UserId_Name");

            save.HasIndex(static entity => new { entity.UserId, entity.UpdatedAt })
                .HasDatabaseName("GameSaves_UserId_UpdatedAt");

            save.HasOne(static entity => entity.User)
                .WithMany()
                .HasForeignKey(static entity => entity.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<SaveAnimalCount>(count =>
        {
            count.ToTable("SaveAnimalCounts", table =>
                table.HasCheckConstraint("CK_SaveAnimalCounts_Count_Positive", "\"Count\" > 0"));

            count.HasKey(static entity => new { entity.SaveId, entity.SpeciesId }).HasName("PK_SaveAnimalCounts");
            count.Property(static entity => entity.SpeciesId).HasMaxLength(SaveAnimalCount.SpeciesIdMaxLength);

            count.HasOne(static entity => entity.Save)
                .WithMany(static save => save.AnimalCounts)
                .HasForeignKey(static entity => entity.SaveId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
