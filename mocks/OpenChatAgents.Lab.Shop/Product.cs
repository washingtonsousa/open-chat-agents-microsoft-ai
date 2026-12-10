namespace OpenChatAgents.Lab.Shop;

public class ProductAttribute
{
    public string Label { get; set; } = "";
    public string Value { get; set; } = "";
}

public class Product
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Brand { get; set; } = "";
    public string Category { get; set; } = "";
    public string Description { get; set; } = "";
    public decimal Price { get; set; }
    /// <summary>Preço antes da promoção; só preenchido quando há desconto.</summary>
    public decimal? OldPrice { get; set; }
    public int Stock { get; set; }
    public double Rating { get; set; }
    public int ReviewCount { get; set; }
    public List<ProductAttribute> Attributes { get; set; } = new();
    /// <summary>Chave do ativo (ex.: products/fone-bluetooth-pro.jpg), nunca uma URL.</summary>
    public string ImageKey { get; set; } = "";
}
