using Microsoft.EntityFrameworkCore;

namespace MyApi.Model
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {
        }

        public DbSet<MachineRequest> MachineRequests { get; set; }

        public DbSet<Employee> Employees { get; set; }

        public DbSet<Inventory> Inventory { get; set; }

        public DbSet<Machine> Machine {get;set;}

        public DbSet<Shop> Shops { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<MachineRequest>()
                .Property(m => m.Amount).HasColumnType("float");
            modelBuilder.Entity<MachineRequest>()
                .Property(m => m.Cashin).HasColumnType("float");
            modelBuilder.Entity<MachineRequest>()
                .Property(m => m.Change).HasColumnType("float");
        }
    }
}