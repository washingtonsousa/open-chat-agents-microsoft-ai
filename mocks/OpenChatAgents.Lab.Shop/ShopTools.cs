using System.ComponentModel;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using OpenChatAgents.Lab.Common;

namespace OpenChatAgents.Lab.Shop;

/// <summary>
/// Tools do mock de e-commerce. Só dados de domínio: preço numérico, atributos como pares rótulo/valor e imagem como chave
/// de ativo. Parâmetros são JsonElement? com padrão (modelos pequenos mandam número como texto e omitem argumentos); erros e
/// "nada encontrado" voltam como texto corrigível, nunca como exceção.
/// </summary>
[McpServerToolType]
public static class ShopTools
{
    private const int ListedAttributes = 4;

    private static readonly HashSet<string> Stopwords = new(StringComparer.Ordinal)
    {
        "de", "da", "do", "das", "dos", "um", "uma", "uns", "o", "a", "os", "as", "e", "ou", "com", "sem", "para", "pra", "por", "em",
        "ate", "ao", "no", "na", "quero", "queria", "preciso", "procuro", "busco", "mostre", "mostra", "me", "reais", "real", "r", "mil",
        "barato", "baratos", "bom", "boa", "melhor", "algum", "alguma", "tem", "ter", "que", "ate",
    };

    private static object Item(Product p, bool allAttributes) => new
    {
        p.Id,
        p.Name,
        p.Brand,
        p.Category,
        p.Description,
        p.Price,
        p.OldPrice,
        p.Stock,
        InStock = p.Stock > 0,
        Rating = Math.Round(p.Rating, 1),
        p.ReviewCount,
        Attributes = (allAttributes ? p.Attributes : p.Attributes.Take(ListedAttributes)).Select(a => new { a.Label, a.Value }).ToList(),
        AttributesCount = p.Attributes.Count,
        Image = p.ImageKey,
    };

    private static string ProductList(string? title, IEnumerable<Product> products, bool allAttributes) =>
        LabText.ToJson(new { Type = "product_list", Title = title, Items = products.Select(p => Item(p, allAttributes)).ToList() });

    /// <summary>Nome, marca, categoria, descrição e valores dos atributos (ex.: "Bluetooth 5.3").</summary>
    private static string SearchableText(Product p) =>
        $"{p.Name} {p.Brand} {p.Category} {p.Description} {string.Join(' ', p.Attributes.Select(a => a.Value))}";

    private static int Score(Product p, IReadOnlyList<string> words)
    {
        var name = LabText.Fold(p.Name);
        var brand = LabText.Fold(p.Brand);
        var category = LabText.Fold(p.Category);
        var rest = LabText.Fold(p.Description + " " + string.Join(' ', p.Attributes.Select(a => a.Value)));
        return words.Sum(w => (name.Contains(w) ? 3 : 0) + (brand.Contains(w) ? 2 : 0) + (category.Contains(w) ? 2 : 0) + (rest.Contains(w) ? 1 : 0));
    }

    [McpServerTool(Name = "search_products", ReadOnly = true)]
    [Description("Busca produtos do catálogo da loja e MOSTRA a lista como cards no chat (preço, avaliação, disponibilidade e foto); não repita a lista em texto. " +
                 "Todos os filtros são opcionais: query (palavras do nome, marca ou descrição, ex.: fone bluetooth), category (use uma categoria existente), " +
                 "min_price e max_price (em reais) e limit (máx. 12). Com query, ordena por relevância; sem query, pelos mais bem avaliados. " +
                 "Use os ids devolvidos em get_product e check_stock; não invente ids, preços nem estoque.")]
    public static async Task<string> SearchProducts(
        IDbContextFactory<ShopDb> factory,
        [Description("Texto da busca, ex.: fone bluetooth")] JsonElement? query = null,
        [Description("Categoria, ex.: audio, celulares, informatica, casa, cozinha, esporte, moda")] JsonElement? category = null,
        [Description("Preço mínimo em reais")] JsonElement? min_price = null,
        [Description("Preço máximo em reais, ex.: 300")] JsonElement? max_price = null,
        [Description("Quantidade de produtos (1 a 12, padrão 6)")] JsonElement? limit = null,
        CancellationToken cancellationToken = default)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        var all = await db.Products.AsNoTracking().ToListAsync(cancellationToken);
        var categories = all.Select(p => p.Category).Distinct().OrderBy(x => x).ToList();

        var q = all.AsEnumerable();
        if (ToolArgs.ToText(category) is { } cat)
        {
            var c = LabText.Fold(cat);
            var matched = categories.Where(x => LabText.Fold(x).Contains(c) || c.Contains(LabText.Fold(x))).ToList();
            if (matched.Count == 0)
                return $"Categoria '{cat}' não existe. Categorias disponíveis: {string.Join(", ", categories)}.";
            q = q.Where(p => matched.Contains(p.Category));
        }
        if (ToolArgs.ToDecimal(min_price) is { } min && min > 0) q = q.Where(p => p.Price >= min);
        if (ToolArgs.ToDecimal(max_price) is { } max && max > 0) q = q.Where(p => p.Price <= max);

        var words = LabText.Fold(ToolArgs.ToText(query)).Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(w => !Stopwords.Contains(w) && !w.All(char.IsDigit)).ToArray(); // modelos pequenos mandam a frase inteira
        var take = ToolArgs.ClampLimit(limit);
        List<Product> result;
        if (words.Length > 0)
        {
            result = q.Where(p => LabText.ContainsAllWords(SearchableText(p), string.Join(' ', words)))
                .OrderByDescending(p => Score(p, words)).ThenByDescending(p => p.Rating).ThenBy(p => p.Id)
                .Take(take).ToList();
            if (result.Count == 0 && words.Length > 1) // nenhuma contém todas as palavras: aceita as que casam com alguma, por relevância
                result = q.Where(p => Score(p, words) > 0)
                    .OrderByDescending(p => Score(p, words)).ThenByDescending(p => p.Rating).ThenBy(p => p.Id)
                    .Take(take).ToList();
        }
        else
        {
            result = q.OrderByDescending(p => p.Rating).ThenByDescending(p => p.ReviewCount).ThenBy(p => p.Id).Take(take).ToList();
        }

        if (result.Count == 0)
            return "Nenhum produto encontrado com esses filtros. Tente usar menos palavras na busca, remover a faixa de preço ou outra categoria. " +
                   $"Categorias disponíveis: {string.Join(", ", categories)}.";
        return ProductList("Produtos encontrados", result, allAttributes: false);
    }

    [McpServerTool(Name = "get_product", ReadOnly = true)]
    [Description("Mostra no chat os detalhes completos de UM produto, com todos os atributos. Use o id devolvido por search_products.")]
    public static async Task<string> GetProduct(
        IDbContextFactory<ShopDb> factory,
        [Description("Id do produto (ex.: prod-02, como devolvido por search_products) ou o nome, ex.: Fone Intra Esportivo")] JsonElement? id = null,
        CancellationToken cancellationToken = default)
    {
        var productId = ToolArgs.ToText(id);
        if (productId is null) return "Erro: informe o id do produto (use search_products para descobrir os ids).";
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        var product = await FindAsync(db, productId, cancellationToken);
        return product is null
            ? $"Erro: produto '{productId}' não encontrado. Use search_products para ver os ids disponíveis."
            : ProductList(null, new[] { product }, allAttributes: true);
    }

    [McpServerTool(Name = "check_stock", ReadOnly = true)]
    [Description("Consulta a quantidade em estoque de um produto e se ele está disponível. Devolve só dados (sem cards): responda ao usuário com a quantidade e a disponibilidade informadas.")]
    public static async Task<string> CheckStock(
        IDbContextFactory<ShopDb> factory,
        [Description("Id do produto (ex.: prod-02, como devolvido por search_products) ou o nome, ex.: Fone Intra Esportivo")] JsonElement? id = null,
        CancellationToken cancellationToken = default)
    {
        var productId = ToolArgs.ToText(id);
        if (productId is null) return "Erro: informe o id do produto (use search_products para descobrir os ids).";
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        var product = await FindAsync(db, productId, cancellationToken);
        if (product is null) return $"Erro: produto '{productId}' não encontrado. Use search_products para ver os ids disponíveis.";
        return LabText.ToJson(new { product.Id, product.Name, product.Stock, Available = product.Stock > 0 });
    }

    private static async Task<Product?> FindAsync(ShopDb db, string id, CancellationToken ct)
    {
        var key = LabText.Fold(id);
        var all = await db.Products.AsNoTracking().ToListAsync(ct);
        var byId = all.FirstOrDefault(p => LabText.Fold(p.Id) == key);
        if (byId is not null) return byId;
        // modelos pequenos mandam o nome em vez do id: aceita se identificar exatamente um produto
        var byName = all.Where(p => LabText.ContainsAllWords($"{p.Name} {p.Brand}", id)).ToList();
        return byName.Count == 1 ? byName[0] : null;
    }
}
