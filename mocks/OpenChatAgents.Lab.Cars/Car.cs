namespace OpenChatAgents.Lab.Cars;

public class Car
{
    public string Id { get; set; } = "";
    public string Brand { get; set; } = "";
    public string Model { get; set; } = "";
    public string Trim { get; set; } = "";
    public int Year { get; set; }
    public int Mileage { get; set; }
    /// <summary>flex, gasolina, diesel, hibrido ou eletrico.</summary>
    public string Fuel { get; set; } = "";
    /// <summary>manual ou automatico.</summary>
    public string Transmission { get; set; } = "";
    /// <summary>hatch, sedan, suv ou picape.</summary>
    public string Body { get; set; } = "";
    public string Color { get; set; } = "";
    public decimal Price { get; set; }
    public List<string> Options { get; set; } = new();
    /// <summary>Chave do ativo (ex.: cars/toyota-corolla-xei-2022.jpg), nunca uma URL.</summary>
    public string ImageKey { get; set; } = "";
}
