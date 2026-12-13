using ControlService.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ControlService.Infrastructure.Persistence;

public class ControlServiceDbContext : DbContext
{
    public ControlServiceDbContext(DbContextOptions<ControlServiceDbContext> options) : base(options)
    {
    }


    public DbSet<Drone> Drones => Set<Drone>();

    public DbSet<Delivery> Deliveries => Set<Delivery>();

    public DbSet<DeliveryAssignment> DeliveryAssignments => Set<DeliveryAssignment>();

    public DbSet<DroneTelemetry> DroneTelemetries => Set<DroneTelemetry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(ControlServiceDbContext).Assembly);
    }
}
