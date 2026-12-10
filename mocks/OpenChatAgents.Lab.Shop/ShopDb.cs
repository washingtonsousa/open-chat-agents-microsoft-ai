using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace OpenChatAgents.Lab.Shop;

public class ShopDb(DbContextOptions<ShopDb> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var p = modelBuilder.Entity<Product>();
        p.HasKey(x => x.Id);
        p.Property(x => x.Price).HasConversion<double>();
        p.Property(x => x.OldPrice).HasConversion<double?>();
        p.Property(x => x.Attributes)
            .HasConversion(
                list => JsonSerializer.Serialize(list, (JsonSerializerOptions?)null),
                json => JsonSerializer.Deserialize<List<ProductAttribute>>(json, (JsonSerializerOptions?)null) ?? new List<ProductAttribute>(),
                new ValueComparer<List<ProductAttribute>>(
                    (a, b) => a!.Select(x => x.Label + "=" + x.Value).SequenceEqual(b!.Select(x => x.Label + "=" + x.Value)),
                    l => l.Aggregate(0, (h, x) => HashCode.Combine(h, x.Label, x.Value)),
                    l => l.Select(x => new ProductAttribute { Label = x.Label, Value = x.Value }).ToList()));
    }
}
