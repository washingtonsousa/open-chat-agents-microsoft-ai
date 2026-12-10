using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using OpenChatAgents.Lab.Cars;

namespace OpenChatAgents.Lab.Tests;

public sealed class CarsFixture : IAsyncLifetime
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"lab-cars-{Guid.NewGuid():N}.db");
    public IDbContextFactory<CarsDb> Factory { get; private set; } = null!;

    private sealed class SqliteFactory(DbContextOptions<CarsDb> options) : IDbContextFactory<CarsDb>
    {
        public CarsDb CreateDbContext() => new(options);
    }

    public async Task InitializeAsync()
    {
        var options = new DbContextOptionsBuilder<CarsDb>().UseSqlite($"Data Source={_path}").Options;
        Factory = new SqliteFactory(options);
        await CarSeed.EnsureAsync(Factory, NullLogger.Instance);
    }

    public Task DisposeAsync()
    {
        foreach (var f in new[] { _path, _path + "-wal", _path + "-shm" }) if (File.Exists(f)) File.Delete(f);
        return Task.CompletedTask;
    }
}

public class CarSeedTests(CarsFixture fx) : IClassFixture<CarsFixture>
{
    [Fact]
    public void Seed_has_enough_variety()
    {
        Assert.True(CarSeed.All.Count >= 20);
        Assert.True(CarSeed.All.Select(c => c.Brand).Distinct().Count() >= 6);
        Assert.Equal(CarSeed.All.Count, CarSeed.All.Select(c => c.Id).Distinct().Count());
        Assert.All(CarSeed.All, c => Assert.Matches(@"^car-\d{2}$", c.Id));
        Assert.Equal(CarSeed.All.Count, CarSeed.All.Select(c => c.ImageKey).Distinct().Count());
        Assert.All(CarSeed.All, c =>
        {
            Assert.True(c.Price > 0);
            Assert.NotEmpty(c.Options);
            Assert.Matches(@"^cars/[a-z0-9\-_]+\.jpg$", c.ImageKey);
        });
    }

    [Fact]
    public async Task Second_start_does_not_duplicate_or_change_rows()
    {
        await using (var db = await fx.Factory.CreateDbContextAsync())
        {
            var first = await db.Cars.FirstAsync();
            first.Price = 1m; // alteração local deve sobreviver (seed não sobrescreve)
            await db.SaveChangesAsync();
        }
        await CarSeed.EnsureAsync(fx.Factory, NullLogger.Instance);
        await using var check = await fx.Factory.CreateDbContextAsync();
        Assert.Equal(CarSeed.All.Count, await check.Cars.CountAsync());
        Assert.Contains(await check.Cars.ToListAsync(), c => c.Price == 1m);
        // restaura para os outros testes da fixture
        var changed = await check.Cars.FirstAsync(c => c.Price == 1m);
        changed.Price = CarSeed.All.First(c => c.Id == changed.Id).Price;
        await check.SaveChangesAsync();
    }
}

public class CarToolsTests(CarsFixture fx) : IClassFixture<CarsFixture>
{
    private static JsonElement J(string json) => JsonDocument.Parse(json).RootElement.Clone();
    private static JsonElement Parse(string text) => JsonDocument.Parse(text).RootElement;

    [Fact]
    public async Task Search_by_brand_and_price_returns_only_matches_sorted_by_price()
    {
        var text = await CarTools.SearchCars(fx.Factory, brand: J("\"Toyota\""), max_price: J("\"150.000\""));
        var root = Parse(text);
        Assert.Equal("vehicle_list", root.GetProperty("type").GetString());
        var items = root.GetProperty("items").EnumerateArray().ToList();
        Assert.NotEmpty(items);
        Assert.All(items, i => { Assert.Equal("Toyota", i.GetProperty("brand").GetString()); Assert.True(i.GetProperty("price").GetDecimal() <= 150000m); });
        var prices = items.Select(i => i.GetProperty("price").GetDecimal()).ToList();
        Assert.Equal(prices.OrderBy(p => p).ToList(), prices);
    }

    [Fact]
    public async Task Search_without_filters_returns_default_limit_without_error()
    {
        var items = Parse(await CarTools.SearchCars(fx.Factory)).GetProperty("items").GetArrayLength();
        Assert.Equal(6, items);
    }

    [Theory]
    [InlineData("999", 12)]
    [InlineData("\"abc\"", 6)]
    [InlineData("0", 1)]
    public async Task Search_respects_limit_ceiling(string limit, int expected)
    {
        var items = Parse(await CarTools.SearchCars(fx.Factory, limit: J(limit))).GetProperty("items").GetArrayLength();
        Assert.Equal(expected, items);
    }

    [Fact]
    public async Task Search_ignores_garbage_filter_values()
    {
        var text = await CarTools.SearchCars(fx.Factory, max_price: J("\"barato\""), min_year: J("\"talvez\""));
        Assert.Equal("vehicle_list", Parse(text).GetProperty("type").GetString());
    }

    [Fact]
    public async Task Search_is_accent_and_case_insensitive()
    {
        var text = await CarTools.SearchCars(fx.Factory, fuel: J("\"HÍBRIDO\""));
        var items = Parse(text).GetProperty("items").EnumerateArray().ToList();
        Assert.NotEmpty(items);
        Assert.All(items, i => Assert.Equal("hibrido", i.GetProperty("fuel").GetString()));
    }

    [Fact]
    public async Task Search_with_no_match_returns_guidance_text_not_an_empty_list()
    {
        var text = await CarTools.SearchCars(fx.Factory, brand: J("\"Ferrari\""));
        Assert.DoesNotContain("\"items\"", text);
        Assert.Contains("Nenhum carro encontrado", text);
        Assert.Contains("Toyota", text); // lista as marcas disponíveis
    }

    [Fact]
    public async Task Search_items_are_domain_data_only()
    {
        var text = await CarTools.SearchCars(fx.Factory, limit: J("3"));
        Assert.DoesNotContain("http", text);
        Assert.DoesNotContain("R$", text);
        var first = Parse(text).GetProperty("items")[0];
        Assert.Equal(JsonValueKind.Number, first.GetProperty("price").ValueKind);
        Assert.Matches(@"^cars/[a-z0-9\-_]+\.jpg$", first.GetProperty("image").GetString()!);
        Assert.True(first.GetProperty("options").GetArrayLength() <= 5);
        Assert.True(first.GetProperty("options_count").GetInt32() >= first.GetProperty("options").GetArrayLength());
    }

    [Fact]
    public async Task GetCar_returns_all_options_and_handles_bad_ids()
    {
        var id = CarSeed.All.First(c => c.Options.Count > 8).Id;
        var item = Parse(await CarTools.GetCar(fx.Factory, J($"\"{id}\""))).GetProperty("items")[0];
        Assert.Equal(item.GetProperty("options_count").GetInt32(), item.GetProperty("options").GetArrayLength());

        Assert.StartsWith("Erro:", await CarTools.GetCar(fx.Factory, J("\"nao-existe\"")));
        Assert.Contains("search_cars", await CarTools.GetCar(fx.Factory, J("\"nao-existe\"")));
        Assert.StartsWith("Erro:", await CarTools.GetCar(fx.Factory));
        Assert.StartsWith("Erro:", await CarTools.GetCar(fx.Factory, J("123")));
    }

    [Fact]
    public async Task Compare_builds_a_table_with_one_column_per_car()
    {
        var ids = string.Join(",", CarSeed.All.Take(3).Select(c => c.Id));
        var root = Parse(await CarTools.CompareCars(fx.Factory, J($"\"{ids}\"")));
        Assert.Equal("table", root.GetProperty("type").GetString());
        Assert.Equal(4, root.GetProperty("columns").GetArrayLength()); // Atributo + 3 carros
        Assert.Contains(root.GetProperty("rows").EnumerateArray(), r => r[0].GetString() == "Preço" && r[1].GetString()!.StartsWith("R$ "));
    }

    [Theory]
    [InlineData("\"car-01\"")]
    [InlineData("\"a,b,c,d,e\"")]
    [InlineData("null")]
    public async Task Compare_with_wrong_count_returns_range_error(string ids)
    {
        var text = await CarTools.CompareCars(fx.Factory, ids == "null" ? null : J(ids));
        Assert.StartsWith("Erro:", text);
        Assert.Contains("2 a 4", text);
    }

    [Fact]
    public async Task Compare_with_unknown_id_names_the_missing_one()
    {
        var text = await CarTools.CompareCars(fx.Factory, J($"\"{CarSeed.All[0].Id},fantasma\""));
        Assert.StartsWith("Erro:", text);
        Assert.Contains("fantasma", text);
    }

    [Fact]
    public async Task Financing_is_deterministic_and_coherent()
    {
        var car = CarSeed.All.First(c => c.Price >= 100000);
        string Call() => CarTools.SimulateFinancing(fx.Factory, J($"\"{car.Id}\""), J("\"30.000\""), J("\"48\"")).Result;
        var a = Call();
        Assert.Equal(a, Call());
        var r = Parse(a);
        Assert.Equal("financing_simulation", r.GetProperty("type").GetString());
        Assert.Equal(car.Price - 30000m, r.GetProperty("financed").GetDecimal());
        Assert.Equal(48, r.GetProperty("months").GetInt32());
        Assert.Equal(r.GetProperty("installment").GetDecimal() * 48, r.GetProperty("total_paid").GetDecimal());
    }

    [Fact]
    public async Task Financing_defaults_and_errors()
    {
        var car = CarSeed.All[0];
        var ok = Parse(await CarTools.SimulateFinancing(fx.Factory, J($"\"{car.Id}\"")));
        Assert.Equal(48, ok.GetProperty("months").GetInt32());
        Assert.Equal(car.Price, ok.GetProperty("financed").GetDecimal());

        Assert.StartsWith("Erro:", await CarTools.SimulateFinancing(fx.Factory, J($"\"{car.Id}\""), J($"{car.Price}")));      // entrada = preço
        Assert.StartsWith("Erro:", await CarTools.SimulateFinancing(fx.Factory, J($"\"{car.Id}\""), J("-5")));                 // negativa
        Assert.StartsWith("Erro:", await CarTools.SimulateFinancing(fx.Factory, J($"\"{car.Id}\""), null, J("3")));            // prazo curto
        Assert.StartsWith("Erro:", await CarTools.SimulateFinancing(fx.Factory, J($"\"{car.Id}\""), null, J("100")));          // prazo longo
        Assert.StartsWith("Erro:", await CarTools.SimulateFinancing(fx.Factory, J("\"nao-existe\"")));
        Assert.StartsWith("Erro:", await CarTools.SimulateFinancing(fx.Factory));
    }

    [Fact]
    public async Task Car_can_be_identified_by_unique_name_instead_of_id()
    {
        var r = JsonDocument.Parse(await CarTools.SimulateFinancing(fx.Factory, JsonDocument.Parse("\"Honda Civic\"").RootElement)).RootElement;
        Assert.Equal("financing_simulation", r.GetProperty("type").GetString());
        Assert.Equal("Civic", r.GetProperty("vehicle").GetProperty("model").GetString());
        // nome ambíguo (vários Toyota) continua sendo erro corrigível
        Assert.StartsWith("Erro:", await CarTools.SimulateFinancing(fx.Factory, JsonDocument.Parse("\"Toyota\"").RootElement));
    }

    [Fact]
    public async Task Textual_null_arguments_do_not_filter_and_transmission_filters()
    {
        var all = JsonDocument.Parse(await CarTools.SearchCars(fx.Factory, brand: JsonDocument.Parse("\"null\"").RootElement, fuel: JsonDocument.Parse("\"flex\"").RootElement,
            max_price: JsonDocument.Parse("\"100000\"").RootElement, limit: JsonDocument.Parse("12").RootElement)).RootElement.GetProperty("items");
        Assert.True(all.GetArrayLength() > 1);

        var auto = JsonDocument.Parse(await CarTools.SearchCars(fx.Factory, transmission: JsonDocument.Parse("\"automáticos\"").RootElement, limit: JsonDocument.Parse("12").RootElement))
            .RootElement.GetProperty("items").EnumerateArray().ToList();
        Assert.NotEmpty(auto);
        Assert.All(auto, i => Assert.Equal("automatico", i.GetProperty("transmission").GetString()));
    }

    [Fact]
    public async Task Compare_accepts_unique_names()
    {
        var r = JsonDocument.Parse(await CarTools.CompareCars(fx.Factory, JsonDocument.Parse("\"Honda Civic, Toyota Corolla\"").RootElement)).RootElement;
        Assert.Equal("table", r.GetProperty("type").GetString());
        Assert.Equal(3, r.GetProperty("columns").GetArrayLength());
    }
}
