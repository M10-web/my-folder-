using Microsoft.EntityFrameworkCore;
using prototip.Models;

namespace prototip.Data
{
    public class TelecomDbContext : DbContext
    {
        public virtual DbSet<Client> Clients { get; set; }
        public virtual DbSet<Tariff> Tariffs { get; set; }
        public virtual DbSet<ServiceItem> Services { get; set; }
        public virtual DbSet<CallRecord> Calls { get; set; }
        public virtual DbSet<BillingRecord> BillingRecords { get; set; }

        public DbSet<ClientServiceLink> ClientServices { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<ClientServiceLink>()
                .HasKey(cs => new { cs.ClientId, cs.ServiceId });
        }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                optionsBuilder.UseNpgsql("Host=localhost;Port=5432;Database=oper;Username=postgres;Password=123456");
            }
        }
    }
}