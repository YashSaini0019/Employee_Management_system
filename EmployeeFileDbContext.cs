using Microsoft.EntityFrameworkCore;

namespace EmployeePersonnelFilePortal.Models
{
    public partial class EmployeeFileDbContext : DbContext
    {
        public EmployeeFileDbContext(DbContextOptions<EmployeeFileDbContext> options)
            : base(options)
        {
        }

        public virtual DbSet<Employee> Employees { get; set; }
        public virtual DbSet<DocumentType> DocumentTypes { get; set; }
        public virtual DbSet<EmployeeFile> EmployeeFiles { get; set; }
        public DbSet<FileTag> FileTags { get; set; }

        public virtual DbSet<Location> Locations { get; set; }
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Employee>().HasKey(e => e.EmployeeId);
            modelBuilder.Entity<DocumentType>().HasKey(d => d.DocumentTypeId);
            modelBuilder.Entity<EmployeeFile>().HasKey(f => f.FileID);
            modelBuilder.Entity<Employee>().HasOne(e => e.Location)
                                           .WithMany(l => l.Employees)
                                           .HasForeignKey(e => e.LocationCode)
                                           .HasPrincipalKey(l => l.LocationCode);
        }
    }
}