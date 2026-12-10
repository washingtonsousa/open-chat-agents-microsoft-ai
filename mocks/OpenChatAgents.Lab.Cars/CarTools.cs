using System.ComponentModel;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using OpenChatAgents.Lab.Common;

namespace OpenChatAgents.Lab.Cars;

/// <summary>
/// Tools do mock de carros. Só dados de domínio: preço numérico, opcionais como lista e imagem como chave de ativo.
/// Parâmetros são JsonElement? com padrão (modelos pequenos mandam número como texto e omitem argumentos); erros e
/// "nada encontrado" voltam como texto corrigível, nunca como exceção.
/// </summary>
[McpServerToolType]
public static class CarTools
{
    private const int ListedOptions = 5;

    private static object Item(Car c, bool allOptions) => new
    {
        c.Id,
        c.Brand,
        c.Model,
        c.Trim,
        c.Year,
        c.Mileage,
        c.Fuel,
        c.Transmission,
        c.Body,
        c.Color,
        c.Price,
        Options = allOptions ? c.Options : c.Options.Take(ListedOptions).ToList(),
        OptionsCount = c.Options.Count,
        Image = c.ImageKey,
    };

    private static string VehicleList(string? title, IEnumerable<Car> cars, bool allOptions) =>
        LabText.ToJson(new { Type = "vehicle_list", Title = title, Items = cars.Select(c => Item(c, allOptions)).ToList() });

    [McpServerTool(Name = "search_cars", ReadOnly = true)]
    [Description("Busca carros do catálogo e MOSTRA a lista como cards no chat (preço, ano, quilometragem, opcionais e foto); não repita a lista em texto. " +
                 "Todos os filtros são opcionais: brand (marca), model (modelo), body (hatch, sedan, suv ou picape), fuel (flex, gasolina, diesel, hibrido), transmission (automatico ou manual), " +
                 "min_year (ano mínimo), max_price (preço máximo em reais) e limit (máx. 12). Devolve os carros em ordem de preço crescente. " +
                 "Use os ids devolvidos em get_car, compare_cars e simulate_financing; não invente ids, preços ou opcionais.")]
    public static async Task<string> SearchCars(
        IDbContextFactory<CarsDb> factory,
        [Description("Marca, ex.: Toyota")] JsonElement? brand = null,
        [Description("Modelo, ex.: Corolla")] JsonElement? model = null,
        [Description("Carroceria: hatch, sedan, suv ou picape")] JsonElement? body = null,
        [Description("Combustível: flex, gasolina, diesel ou hibrido")] JsonElement? fuel = null,
        [Description("Câmbio: automatico ou manual")] JsonElement? transmission = null,
        [Description("Ano mínimo, ex.: 2021")] JsonElement? min_year = null,
        [Description("Preço máximo em reais, ex.: 150000")] JsonElement? max_price = null,
        [Description("Quantidade de carros (1 a 12, padrão 6)")] JsonElement? limit = null,
        CancellationToken cancellationToken = default)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        var all = await db.Cars.AsNoTracking().ToListAsync(cancellationToken);

        var q = all.AsEnumerable();
        if (ToolArgs.ToText(brand) is { } b) q = q.Where(c => LabText.ContainsAllWords(c.Brand, b));
        if (ToolArgs.ToText(model) is { } m) q = q.Where(c => LabText.ContainsAllWords($"{c.Model} {c.Trim}", m));
        if (ToolArgs.ToText(body) is { } bd) q = q.Where(c => LabText.Fold(c.Body) == LabText.Fold(bd));
        if (ToolArgs.ToText(transmission) is { } tr) q = q.Where(c => LabText.Fold(c.Transmission).StartsWith(LabText.Fold(tr).Length >= 4 ? LabText.Fold(tr)[..4] : LabText.Fold(tr)));
        if (ToolArgs.ToText(fuel) is { } f) q = q.Where(c => LabText.Fold(c.Fuel) == LabText.Fold(f) || (LabText.Fold(f) == "eletrico" && LabText.Fold(c.Fuel) == "eletrico"));
        if (ToolArgs.ToInt(min_year) is { } y) q = q.Where(c => c.Year >= y);
        if (ToolArgs.ToDecimal(max_price) is { } p && p > 0) q = q.Where(c => c.Price <= p);

        var take = ToolArgs.ClampLimit(limit);
        var result = q.OrderBy(c => c.Price).ThenBy(c => c.Id).Take(take).ToList();
        if (result.Count == 0)
        {
            var brands = string.Join(", ", all.Select(c => c.Brand).Distinct().OrderBy(x => x));
            return "Nenhum carro encontrado com esses filtros. Tente remover algum (preço máximo, ano mínimo, combustível ou carroceria). " +
                   $"Marcas disponíveis: {brands}.";
        }
        return VehicleList("Carros encontrados", result, allOptions: false);
    }

    [McpServerTool(Name = "get_car", ReadOnly = true)]
    [Description("Mostra no chat os detalhes completos de UM carro, com a lista inteira de opcionais. Use o id devolvido por search_cars.")]
    public static async Task<string> GetCar(
        IDbContextFactory<CarsDb> factory,
        [Description("Id do carro, como devolvido por search_cars")] JsonElement? id = null,
        CancellationToken cancellationToken = default)
    {
        var carId = ToolArgs.ToText(id);
        if (carId is null) return "Erro: informe o id do carro (use search_cars para descobrir os ids).";
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        var car = await FindAsync(db, carId, cancellationToken);
        return car is null
            ? $"Erro: carro '{carId}' não encontrado. Use search_cars para ver os ids disponíveis."
            : VehicleList(null, new[] { car }, allOptions: true);
    }

    [McpServerTool(Name = "compare_cars", ReadOnly = true)]
    [Description("Compara de 2 a 4 carros lado a lado em uma tabela (preço, ano, quilometragem, combustível, câmbio, carroceria e número de opcionais). " +
                 "ids é uma lista separada por vírgulas com os ids devolvidos por search_cars (se não os tiver, chame search_cars antes; não invente ids). A tabela já aparece no chat: não a repita em texto.")]
    public static async Task<string> CompareCars(
        IDbContextFactory<CarsDb> factory,
        [Description("Ids separados por vírgula (ex.: car-05,car-01) ou nomes únicos (ex.: Honda Civic, Toyota Corolla)")] JsonElement? ids = null,
        CancellationToken cancellationToken = default)
    {
        var list = ToolArgs.ToIdList(ids);
        if (list.Count is < 2 or > 4)
            return "Erro: informe de 2 a 4 ids de carros separados por vírgula (use search_cars para descobrir os ids).";

        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        var cars = new List<Car>();
        var missing = new List<string>();
        foreach (var id in list)
        {
            var car = await FindAsync(db, id, cancellationToken);
            if (car is null) missing.Add(id); else cars.Add(car);
        }
        if (missing.Count > 0)
            return $"Erro: carro(s) não encontrado(s): {string.Join(", ", missing)}. Use search_cars para ver os ids disponíveis.";

        var columns = new List<string> { "Atributo" };
        columns.AddRange(cars.Select(c => $"{c.Brand} {c.Model} {c.Year}"));
        string[] Row(string label, Func<Car, string> value) => new[] { label }.Concat(cars.Select(value)).ToArray();
        var rows = new List<string[]>
        {
            Row("Versão", c => c.Trim),
            Row("Preço", c => LabText.Brl(c.Price)),
            Row("Ano", c => c.Year.ToString()),
            Row("Quilometragem", c => $"{c.Mileage:N0} km".Replace(',', '.')),
            Row("Combustível", c => c.Fuel),
            Row("Câmbio", c => c.Transmission),
            Row("Carroceria", c => c.Body),
            Row("Opcionais", c => c.Options.Count.ToString()),
        };
        return LabText.ToJson(new { Type = "table", Title = "Comparação de carros", Columns = columns, Rows = rows });
    }

    [McpServerTool(Name = "simulate_financing", ReadOnly = true)]
    [Description("Simula o financiamento de um carro (tabela Price, taxa fixa ilustrativa de 1,49% ao mês) e mostra o resumo no chat. " +
                 "Informe o id do carro, down_payment (entrada em reais, padrão 0) e months (parcelas de 6 a 72, padrão 48). " +
                 "É uma simulação de demonstração, não uma oferta; explique os números devolvidos sem alterá-los.")]
    public static async Task<string> SimulateFinancing(
        IDbContextFactory<CarsDb> factory,
        [Description("Id do carro (ex.: car-05, como devolvido por search_cars) ou o nome, ex.: Honda Civic")] JsonElement? car_id = null,
        [Description("Valor da entrada em reais, ex.: 30000")] JsonElement? down_payment = null,
        [Description("Número de parcelas, de 6 a 72")] JsonElement? months = null,
        CancellationToken cancellationToken = default)
    {
        var carId = ToolArgs.ToText(car_id);
        if (carId is null) return "Erro: informe o id do carro (use search_cars para descobrir os ids).";
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        var car = await FindAsync(db, carId, cancellationToken);
        if (car is null) return $"Erro: carro '{carId}' não encontrado. Use search_cars para ver os ids disponíveis.";

        var down = ToolArgs.ToDecimal(down_payment) ?? 0m;
        var term = ToolArgs.ToInt(months) ?? 48;
        var (result, error) = FinancingCalculator.Simulate(car.Price, down, term);
        if (result is null) return error!;

        return LabText.ToJson(new
        {
            Type = "financing_simulation",
            Vehicle = new { car.Id, car.Brand, car.Model, car.Trim, car.Year, Image = car.ImageKey },
            result.Price,
            result.DownPayment,
            result.Financed,
            result.Months,
            result.MonthlyRatePercent,
            result.Installment,
            result.TotalPaid,
            Note = "Simulação ilustrativa com taxa fixa do mock; não é uma oferta de crédito.",
        });
    }

    private static async Task<Car?> FindAsync(CarsDb db, string id, CancellationToken ct)
    {
        var key = LabText.Fold(id);
        var all = await db.Cars.AsNoTracking().ToListAsync(ct);
        var byId = all.FirstOrDefault(c => LabText.Fold(c.Id) == key);
        if (byId is not null) return byId;
        // modelos pequenos mandam o nome ("Honda Civic") em vez do id: aceita se identificar exatamente um carro
        var byName = all.Where(c => LabText.ContainsAllWords($"{c.Brand} {c.Model} {c.Trim} {c.Year}", id)).ToList();
        if (byName.Count > 1) // "Toyota Corolla" casa também com "Corolla Cross": prefere o nome exato marca + modelo
            byName = byName.Where(c => LabText.Fold($"{c.Brand} {c.Model}") == LabText.Fold(id)).ToList();
        return byName.Count == 1 ? byName[0] : null;
    }
}
