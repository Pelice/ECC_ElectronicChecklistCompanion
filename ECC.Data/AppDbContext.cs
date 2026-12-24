using ECC.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace ECC.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<Airplane> Airplanes { get; set; }
        public DbSet<Checklist> Checklists { get; set; }
        public DbSet<ChecklistSection> ChecklistSections { get; set; }
        public DbSet<ChecklistItem> ChecklistItems { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Airplane configuration
            modelBuilder.Entity<Airplane>(entity =>
            {
                entity.HasKey(e => e.AirplaneId);
                entity.Property(e => e.AirplaneName).IsRequired().HasMaxLength(200);
                entity.Property(e => e.SimConnectName).HasMaxLength(200);
                entity.HasMany(e => e.Checklist)
                      .WithOne()
                      .HasForeignKey(c => c.AirplaneId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            // Checklist configuration
            modelBuilder.Entity<Checklist>(entity =>
            {
                entity.HasKey(e => e.ChecklistId);
                entity.Property(e => e.ChecklistName).IsRequired().HasMaxLength(200);
                entity.HasMany(e => e.Sections)
                      .WithOne()
                      .HasForeignKey(s => s.ChecklistId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            // ChecklistSection configuration
            modelBuilder.Entity<ChecklistSection>(entity =>
            {
                entity.HasKey(e => e.SectionId);
                entity.Property(e => e.SectionName).HasMaxLength(200);
                entity.HasMany(e => e.ChecklistItems)
                      .WithOne()
                      .HasForeignKey(i => i.SectionId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            // ChecklistItem configuration
            modelBuilder.Entity<ChecklistItem>(entity =>
            {
                entity.HasKey(e => e.ChecklistItemId);
                entity.Property(e => e.Description).HasMaxLength(500);
                entity.Property(e => e.Value).HasMaxLength(200);
                entity.Property(e => e.Notes).HasMaxLength(1000);
                entity.Property(e => e.Image).HasMaxLength(500);
                entity.Property(e => e.TextColor).HasMaxLength(50);
                entity.Property(e => e.TextBackgroundColor).HasMaxLength(50);
                entity.Property(e => e.SimConnect_VarID).HasMaxLength(200);
                entity.Property(e => e.SimConnect_Unit).HasMaxLength(100);
                entity.Property(e => e.SimConnect_DataType).HasMaxLength(50);
                entity.Property(e => e.SimConnect_ExpectedExactValue).HasMaxLength(200);
                entity.Property(e => e.SimConnect_ExpectedMinValue).HasMaxLength(200);
                entity.Property(e => e.SimConnect_ExpectedMaxValue).HasMaxLength(200);
                entity.Property(e => e.Fsuipc_VarID).HasMaxLength(200);
                entity.Property(e => e.Fsuipc_ExpectedExactValue).HasMaxLength(200);
                entity.Property(e => e.Fsuipc_ExpectedMinValue).HasMaxLength(200);
                entity.Property(e => e.Fsuipc_ExpectedMaxValue).HasMaxLength(200);
                entity.Ignore(e => e.itemId); // computed property, not mapped
            });
        }
    }
}
