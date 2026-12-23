using ksp1.Services;
using Microsoft.EntityFrameworkCore;

namespace ksp1.Models
{
    public class Context : DbContext
    {
        public Context(DbContextOptions<Context> options) : base(options)
        {
        }
        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            // Connection string Program.cs uzerinden configuration/env ile verilir.
            // Burada gizli bilgi tutmuyoruz.
        }

        public DbSet<Hayvann> Hayvanlar { get; set; }
        public DbSet<Gider> Giderler { get; set; }
        public DbSet<Admin> Admins { get; set; }
        public DbSet<Cari> Cariler { get; set; }
        public DbSet<CariIslem> CariIslemler { get; set; }
        public DbSet<HazirUrun> HazirUrunler { get; set; }
        public DbSet<AuditLog> AuditLogs { get; set; }
        public DbSet<User> Users { get; set; }
        public DbSet<CariKategori> CariKategorileri { get; set; }
        public DbSet<OdemePlani> OdemePlanlari { get; set; }
        public DbSet<AbonelikTalebi> AbonelikTalepleri { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.HasDefaultSchema(DatabaseSchema.Name);

            modelBuilder.Entity<CariIslem>()
                .HasOne(x => x.Cari)
                .WithMany(x => x.Islemler)
                .HasForeignKey(x => x.CariId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Hayvann>()
                .HasOne(x => x.Cari)
                .WithMany()
                .HasForeignKey(x => x.CariId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<User>()
                .HasIndex(x => x.Username)
                .IsUnique();

            modelBuilder.Entity<User>()
                .HasIndex(x => x.Email)
                .IsUnique();

            modelBuilder.Entity<User>()
                .HasIndex(x => x.TradeCode);

            modelBuilder.Entity<HazirUrun>()
                .HasIndex(x => new { x.OwnerAdminId, x.Ad })
                .IsUnique();

            modelBuilder.Entity<CariKategori>()
                .HasIndex(x => new { x.OwnerAdminId, x.Ad })
                .IsUnique();

            modelBuilder.Entity<OdemePlani>()
                .HasOne(x => x.Cari)
                .WithMany()
                .HasForeignKey(x => x.CariId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<AbonelikTalebi>()
                .ToTable("AbonelikTalepleri", DatabaseSchema.SubscriptionName)
                .HasIndex(x => x.UserId);

            modelBuilder.Entity<AbonelikTalebi>()
                .Property(x => x.Amount)
                .HasPrecision(18, 2);
        }
    }
}
