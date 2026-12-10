
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using ColdChainMonitor.Models;

namespace ColdChainMonitor.Data
{
    public class ApplicationDbContext : IdentityDbContext<IdentityUser>
    {
        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Product> Products { get; set; }
        public DbSet<Shipment> Shipments { get; set; }
        public DbSet<TemperatureLog> TemperatureLogs { get; set; }
        public DbSet<Alert> Alerts { get; set; }
        public DbSet<IssueReport> IssueReports { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Product>()
                .Property(p => p.MinTemperature)
                .HasPrecision(10, 2);

            modelBuilder.Entity<Product>()
                .Property(p => p.MaxTemperature)
                .HasPrecision(10, 2);

            modelBuilder.Entity<TemperatureLog>()
                .Property(t => t.Temperature)
                .HasPrecision(10, 2);

            modelBuilder.Entity<Shipment>()
                .HasIndex(s => s.ShipmentNumber)
                .IsUnique();

            modelBuilder.Entity<Shipment>()
                .HasOne(s => s.Product)
                .WithMany(p => p.Shipments)
                .HasForeignKey(s => s.ProductId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Shipment>()
                .HasOne(s => s.AssignedToUser)
                .WithMany()
                .HasForeignKey(s => s.AssignedToUserId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<TemperatureLog>()
                .HasOne(t => t.Shipment)
                .WithMany(s => s.TemperatureLogs)
                .HasForeignKey(t => t.ShipmentId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Alert>()
                .HasOne(a => a.Shipment)
                .WithMany(s => s.Alerts)
                .HasForeignKey(a => a.ShipmentId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Alert>()
                .HasOne(a => a.TemperatureLog)
                .WithMany()
                .HasForeignKey(a => a.TemperatureLogId)
                .OnDelete(DeleteBehavior.NoAction);

            // Worker Issue Reports
            modelBuilder.Entity<IssueReport>()
                .HasOne(i => i.Shipment)
                .WithMany()
                .HasForeignKey(i => i.ShipmentId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
