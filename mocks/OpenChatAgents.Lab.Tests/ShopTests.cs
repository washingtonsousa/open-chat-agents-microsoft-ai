using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using OpenChatAgents.Lab.Shop;

namespace OpenChatAgents.Lab.Tests;

public sealed class ShopFixture : IAsyncLifetime
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"lab-shop-{Guid.NewGuid():N}.db");
    public IDbContextFactory<ShopDb> Factory { get; private set; } = null!;

    private sealed class SqliteFactory(DbContextOptions<ShopDb> options) : IDbContextFactory<ShopDb>
    {
        public ShopDb CreateDbContext() => new(options);
    }

    public async Task InitializeAsync()
    {
        var options = new DbContextOptionsBuilder<ShopDb>().UseSqlite($"Data Source={_path}").Options;
        Factory = new SqliteFactory(options);
        await ProductSeed.EnsureAsync(Factory, NullLogger.Instance);
    }

    public Task DisposeAsync()
    {
        foreach (var f in new[] { _path, _path + "-wal", _path + "-shm" }) if (File.Exists(f)) File.Delete(f);
        return Task.CompletedTask;
    }
}

public class ProductSeedTests(ShopFixture fx) : IClassFixture<ShopFixture>
{
    [Fact]
    public void Seed_has_enough_variety_and_valid_data()
    {
        Assert.True(ProductSeed.All.Count >= 36);
        Assert.True(ProductSeed.All.Select(p => p.Category).Distinct().Count() >= 6);
        Assert.Equal(ProductSeed.All.Count, ProductSeed.All.Select(p => p.Id).Distinct().Count());
        Assert.Equal(ProductSeed.All.Count, ProductSeed.All.Select(p => p.ImageKey).Distinct().Count());
        Assert.All(ProductSeed.All, p =>
        {
            Assert.Matches(@"^prod-\d{2}$", p.Id);
            Assert.Matches(@"^products/[a-z0-9\-_]+\.jpg$", p.ImageKey);
            Assert.True(p.Price > 0);
            Assert.InRange(p.Rating, 0, 5);
            Assert.True(p.OldPrice is null || p.OldPrice > p.Price);
            Assert.NotEmpty(p.Attributes);
            Assert.All(p.Attributes, a => { Assert.NotEmpty(a.Label); Assert.NotEmpty(a.Value); });
        });
    }

    [Fact]
    public async Task Second_start_does_not_duplicate()
    {
        await ProductSeed.EnsureAsync(fx.Factory, NullLogger.Instance);
        await using var db = await fx.Factory.CreateDbContextAsync();
        Assert.Equal(ProductSeed.All.Count, await db.Products.CountAsync());
    }

    [Fact]
    public async Task Attributes_and_old_price_roundtrip_through_the_database()
    {
        await using var db = await fx.Factory.CreateDbContextAsync();
        var expected = ProductSeed.All.First(p => p.OldPrice is not null && p.Attributes.Count >= 3);
        var stored = await db.Products.AsNoTracking().FirstAsync(p => p.Id == expected.Id);
        Assert.Equal(expected.OldPrice, stored.OldPrice);
        Assert.Equal(expected.Attributes.Select(a => a.Label + a.Value), stored.Attributes.Select(a => a.Label + a.Value));
    }
}

public class ShopToolsTests(ShopFixture fx) : IClassFixture<ShopFixture>
{
    private static JsonElement J(string json) => JsonDocument.Parse(json).RootElement.Clone();
    private static JsonElement Parse(string text) => JsonDocument.Parse(text).RootElement;

    [Fact]
    public async Task Text_and_price_filter_return_only_matches()
    {
        var root = Parse(await ShopTools.SearchProducts(fx.Factory, query: J("\"fone\""), max_price: J("\"300\"")));
        Assert.Equal("product_list", root.GetProperty("type").GetString());
        var items = root.GetProperty("items").EnumerateArray().ToList();
        Assert.NotEmpty(items);
        Assert.All(items, i =>
        {
            Assert.True(i.GetProperty("price").GetDecimal() <= 300m);
            Assert.Contains("fone", (i.GetProperty("name").GetString() + i.GetProperty("description").GetString()).ToLowerInvariant());
        });
    }

    [Fact]
    public async Task Text_search_ranks_name_matches_first()
    {
        var items = Parse(await ShopTools.SearchProducts(fx.Factory, query: J("\"fone bluetooth\""))).GetProperty("items").EnumerateArray().ToList();
        Assert.Contains("Fone", items[0].GetProperty("name").GetString());
    }

    [Fact]
    public async Task Text_search_also_matches_attribute_values()
    {
        // "bluetooth" só aparece nos atributos (Conexão) do fone esportivo
        var names = Parse(await ShopTools.SearchProducts(fx.Factory, query: J("\"fone bluetooth\""), limit: J("12")))
            .GetProperty("items").EnumerateArray().Select(i => i.GetProperty("name").GetString()).ToList();
        Assert.Contains("Fone Intra Esportivo", names);
    }

    [Fact]
    public async Task Full_natural_language_sentence_still_finds_products()
    {
        var text = await ShopTools.SearchProducts(fx.Factory, query: J("\"Quero um fone bluetooth de até 500 reais\""), max_price: J("500"));
        var items = Parse(text).GetProperty("items").EnumerateArray().ToList();
        Assert.NotEmpty(items);
        Assert.Contains("Fone", items[0].GetProperty("name").GetString());
        Assert.All(items, i => Assert.True(i.GetProperty("price").GetDecimal() <= 500m));
    }

    [Fact]
    public async Task Without_text_orders_by_rating()
    {
        var ratings = Parse(await ShopTools.SearchProducts(fx.Factory, limit: J("12"))).GetProperty("items").EnumerateArray()
            .Select(i => i.GetProperty("rating").GetDouble()).ToList();
        Assert.Equal(ratings.OrderByDescending(r => r).ToList(), ratings);
    }

    [Theory]
    [InlineData("\"AUDIO\"")]
    [InlineData("\"áudio\"")]
    [InlineData("\"celular\"")]
    public async Task Category_is_case_and_accent_insensitive_and_tolerates_singular(string category)
    {
        var text = await ShopTools.SearchProducts(fx.Factory, category: J(category));
        Assert.Equal("product_list", Parse(text).GetProperty("type").GetString());
    }

    [Fact]
    public async Task Unknown_category_lists_the_valid_ones()
    {
        var text = await ShopTools.SearchProducts(fx.Factory, category: J("\"jardinagem\""));
        Assert.DoesNotContain("\"items\"", text);
        Assert.Contains("não existe", text);
        Assert.Contains("cozinha", text);
    }

    [Fact]
    public async Task No_match_returns_guidance_not_an_empty_list()
    {
        var text = await ShopTools.SearchProducts(fx.Factory, query: J("\"xyzabc\""));
        Assert.DoesNotContain("\"items\"", text);
        Assert.Contains("Nenhum produto encontrado", text);
    }

    [Theory]
    [InlineData(null, 6)]
    [InlineData("999", 12)]
    [InlineData("\"abc\"", 6)]
    [InlineData("2", 2)]
    public async Task Limit_defaults_and_ceiling(string? limit, int expected)
    {
        var n = Parse(await ShopTools.SearchProducts(fx.Factory, limit: limit is null ? null : J(limit))).GetProperty("items").GetArrayLength();
        Assert.Equal(expected, n);
    }

    [Fact]
    public async Task Garbage_prices_are_ignored()
    {
        var text = await ShopTools.SearchProducts(fx.Factory, min_price: J("\"caro\""), max_price: J("[1,2]"));
        Assert.Equal("product_list", Parse(text).GetProperty("type").GetString());
    }

    [Fact]
    public async Task Items_are_domain_data_only()
    {
        var text = await ShopTools.SearchProducts(fx.Factory, limit: J("4"));
        Assert.DoesNotContain("http", text);
        Assert.DoesNotContain("R$", text);
        var first = Parse(text).GetProperty("items")[0];
        Assert.Equal(JsonValueKind.Number, first.GetProperty("price").ValueKind);
        Assert.Matches(@"^products/[a-z0-9\-_]+\.jpg$", first.GetProperty("image").GetString()!);
        Assert.True(first.GetProperty("attributes").GetArrayLength() <= 4);
    }

    [Fact]
    public async Task GetProduct_returns_all_attributes_and_handles_bad_ids()
    {
        var id = ProductSeed.All.First(p => p.Attributes.Count > 4).Id;
        var item = Parse(await ShopTools.GetProduct(fx.Factory, J($"\"{id}\""))).GetProperty("items")[0];
        Assert.Equal(item.GetProperty("attributes_count").GetInt32(), item.GetProperty("attributes").GetArrayLength());

        var bad = await ShopTools.GetProduct(fx.Factory, J("\"nao-existe\""));
        Assert.StartsWith("Erro:", bad);
        Assert.Contains("search_products", bad);
        Assert.StartsWith("Erro:", await ShopTools.GetProduct(fx.Factory));
    }

    [Fact]
    public async Task CheckStock_reports_quantity_and_availability_without_ui_type()
    {
        var inStock = ProductSeed.All.First(p => p.Stock > 0);
        var r = Parse(await ShopTools.CheckStock(fx.Factory, J($"\"{inStock.Id}\"")));
        Assert.False(r.TryGetProperty("type", out _));
        Assert.Equal(inStock.Stock, r.GetProperty("stock").GetInt32());
        Assert.True(r.GetProperty("available").GetBoolean());

        Assert.StartsWith("Erro:", await ShopTools.CheckStock(fx.Factory, J("\"x\"")));
        Assert.StartsWith("Erro:", await ShopTools.CheckStock(fx.Factory));
    }

    [Fact]
    public async Task Product_can_be_identified_by_unique_name()
    {
        var r = Parse(await ShopTools.CheckStock(fx.Factory, J("\"Fone Intra Esportivo\"")));
        Assert.Equal("Fone Intra Esportivo", r.GetProperty("name").GetString());
        Assert.StartsWith("Erro:", await ShopTools.CheckStock(fx.Factory, J("\"Fone\""))); // ambíguo
    }

    [Fact]
    public async Task CheckStock_zero_stock_is_unavailable()
    {
        var original = ProductSeed.All.First(p => p.Id == "prod-01").Stock;
        await SetStock("prod-01", 0);
        try
        {
            var r = Parse(await ShopTools.CheckStock(fx.Factory, J("\"prod-01\"")));
            Assert.Equal(0, r.GetProperty("stock").GetInt32());
            Assert.False(r.GetProperty("available").GetBoolean());
            var item = Parse(await ShopTools.GetProduct(fx.Factory, J("\"prod-01\""))).GetProperty("items")[0];
            Assert.False(item.GetProperty("in_stock").GetBoolean());
        }
        finally
        {
            await SetStock("prod-01", original); // a fixture é compartilhada pelos testes da classe
        }
    }

    private async Task SetStock(string id, int stock)
    {
        await using var db = await fx.Factory.CreateDbContextAsync();
        var p = await db.Products.FirstAsync(x => x.Id == id);
        p.Stock = stock;
        await db.SaveChangesAsync();
    }
}
