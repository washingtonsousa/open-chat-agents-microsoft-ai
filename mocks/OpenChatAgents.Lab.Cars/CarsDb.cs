using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace OpenChatAgents.Lab.Cars;

public class CarsDb(DbContextOptions<CarsDb> options) : DbContext(options)
{
    public DbSet<Car> Cars => Set<Car>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var car = modelBuilder.Entity<Car>();
        car.HasKey(c => c.Id);
        car.Property(c => c.Price).HasConversion<double>(); // SQLite não tem decimal; os preços do seed são inteiros
        car.Property(c => c.Options)
            .HasConversion(
                list => JsonSerializer.Serialize(list, (JsonSerializerOptions?)null),
                json => JsonSerializer.Deserialize<List<string>>(json, (JsonSerializerOptions?)null) ?? new List<string>(),
                new ValueComparer<List<string>>(
                    (a, b) => a!.SequenceEqual(b!),
                    l => l.Aggregate(0, (h, s) => HashCode.Combine(h, s.GetHashCode())),
                    l => l.ToList()));
    }
}
