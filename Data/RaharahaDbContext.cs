using System.Dynamic;
using Microsoft.EntityFrameworkCore;
using raharaha.Models;
namespace raharaha.Data;
public class RaharahaContext(DbContextOptions<RaharahaContext> options) : DbContext(options){
   public DbSet<Asa> Asa_s => Set<Asa>();
   public DbSet<Mpiasa> Mpiasa_s => Set<Mpiasa>();  
   public DbSet<Session> Sessions => Set<Session>();
   protected override void OnModelCreating (ModelBuilder modelBuilder){
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(RaharahaContext).Assembly);
        modelBuilder.Entity<Mpiasa>(e => {
            e.Property(u => u.Anarana).HasMaxLength(40);
            e.HasIndex(u => u.Anarana).IsUnique();
        });
   }
   protected override void ConfigureConventions(ModelConfigurationBuilder builder){
        builder.Properties<decimal>().HavePrecision(18,2);
    }
}