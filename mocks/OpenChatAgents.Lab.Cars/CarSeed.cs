using Microsoft.EntityFrameworkCore;

namespace OpenChatAgents.Lab.Cars;

/// <summary>Catálogo fictício (valores aproximados, em BRL, só para demonstração).</summary>
public static class CarSeed
{
    private static readonly string[] Basic = { "Ar-condicionado", "Direção elétrica", "Vidros elétricos", "Travas elétricas", "Airbag duplo", "Freios ABS" };
    private static readonly string[] Mid = { "Central multimídia", "Câmera de ré", "Sensor de estacionamento", "Controle de velocidade", "Faróis de LED", "Rodas de liga leve" };
    private static readonly string[] Top = { "Teto solar", "Bancos de couro", "Piloto automático adaptativo", "Alerta de ponto cego", "Carregador de celular por indução", "Frenagem autônoma de emergência" };

    private static List<string> Opts(int mid, int top) => Basic.Concat(Mid.Take(mid)).Concat(Top.Take(top)).ToList();

    // ids curtos e estáveis (car-01, car-02...): modelos pequenos copiam id curto sem errar. Novos carros entram só no FIM da lista.
    private static int _next;

    private static Car C(string brand, string model, string trim, int year, int km, string fuel, string trans, string body, string color, int price, int mid, int top)
    {
        var slug = $"{brand}-{model}-{trim}-{year}".ToLowerInvariant().Replace(' ', '-').Replace(".", "");
        return new Car
        {
            Id = $"car-{++_next:00}",
            Brand = brand, Model = model, Trim = trim, Year = year, Mileage = km, Fuel = fuel, Transmission = trans,
            Body = body, Color = color, Price = price, Options = Opts(mid, top), ImageKey = $"cars/{slug}.jpg",
        };
    }

    public static IReadOnlyList<Car> All { get; } = new List<Car>
    {
        C("Toyota", "Corolla", "XEi 2.0", 2022, 35000, "flex", "automatico", "sedan", "prata", 139900, 6, 2),
        C("Toyota", "Corolla Cross", "XRX Hybrid", 2023, 18000, "hibrido", "automatico", "suv", "branco", 189900, 6, 5),
        C("Toyota", "Hilux", "SRV 2.8", 2021, 62000, "diesel", "automatico", "picape", "preto", 259900, 6, 3),
        C("Toyota", "Yaris", "XL Plus", 2022, 28000, "flex", "automatico", "hatch", "vermelho", 98900, 3, 0),
        C("Honda", "Civic", "Touring 1.5 Turbo", 2021, 41000, "gasolina", "automatico", "sedan", "cinza", 149900, 6, 4),
        C("Honda", "HR-V", "EXL 1.5", 2022, 30000, "flex", "automatico", "suv", "azul", 144900, 6, 2),
        C("Honda", "Fit", "EX 1.5", 2019, 58000, "flex", "automatico", "hatch", "prata", 79900, 3, 0),
        C("Volkswagen", "Polo", "Highline 200 TSI", 2023, 15000, "flex", "automatico", "hatch", "branco", 112900, 5, 1),
        C("Volkswagen", "T-Cross", "Highline 250 TSI", 2022, 33000, "flex", "automatico", "suv", "cinza", 129900, 6, 2),
        C("Volkswagen", "Nivus", "Highline 200 TSI", 2022, 27000, "flex", "automatico", "suv", "preto", 119900, 6, 1),
        C("Volkswagen", "Gol", "1.0 MPI", 2020, 52000, "flex", "manual", "hatch", "branco", 49900, 0, 0),
        C("Chevrolet", "Onix", "Premier 1.0 Turbo", 2023, 12000, "flex", "automatico", "hatch", "vermelho", 105900, 5, 1),
        C("Chevrolet", "Tracker", "Premier 1.2 Turbo", 2022, 26000, "flex", "automatico", "suv", "prata", 126900, 6, 3),
        C("Chevrolet", "S10", "High Country 2.8", 2022, 45000, "diesel", "automatico", "picape", "branco", 269900, 6, 4),
        C("Fiat", "Argo", "Drive 1.3", 2022, 29000, "flex", "manual", "hatch", "cinza", 68900, 3, 0),
        C("Fiat", "Pulse", "Impetus 1.0 Turbo", 2023, 14000, "flex", "automatico", "suv", "azul", 112900, 5, 1),
        C("Fiat", "Toro", "Volcano 2.0 Diesel", 2021, 55000, "diesel", "automatico", "picape", "preto", 169900, 6, 2),
        C("Fiat", "Mobi", "Like 1.0", 2021, 33000, "flex", "manual", "hatch", "branco", 49900, 1, 0),
        C("Hyundai", "HB20", "Platinum 1.0 Turbo", 2022, 24000, "flex", "automatico", "hatch", "cinza", 94900, 6, 2),
        C("Hyundai", "Creta", "Ultimate 2.0", 2023, 17000, "flex", "automatico", "suv", "branco", 159900, 6, 6),
        C("Jeep", "Renegade", "Longitude 1.3 Turbo", 2022, 36000, "flex", "automatico", "suv", "verde", 124900, 6, 1),
        C("Jeep", "Compass", "Limited 1.3 Turbo", 2022, 31000, "flex", "automatico", "suv", "preto", 169900, 6, 4),
        C("Renault", "Kwid", "Zen 1.0", 2023, 11000, "flex", "manual", "hatch", "laranja", 59900, 2, 0),
        C("Nissan", "Kicks", "Advance 1.6", 2022, 29000, "flex", "automatico", "suv", "prata", 109900, 6, 1),
    };

    /// <summary>Cria o banco se preciso e insere o que falta (por id), sem duplicar nem alterar o que já existe.</summary>
    public static async Task EnsureAsync(IDbContextFactory<CarsDb> factory, ILogger logger)
    {
        await using var db = await factory.CreateDbContextAsync();
        await db.Database.EnsureCreatedAsync();
        var existing = await db.Cars.Select(c => c.Id).ToListAsync();
        var missing = All.Where(c => !existing.Contains(c.Id)).ToList();
        if (missing.Count > 0)
        {
            db.Cars.AddRange(missing);
            await db.SaveChangesAsync();
        }
        logger.LogInformation("Catálogo de carros: {Total} veículos ({Added} novos)", All.Count, missing.Count);
    }
}
