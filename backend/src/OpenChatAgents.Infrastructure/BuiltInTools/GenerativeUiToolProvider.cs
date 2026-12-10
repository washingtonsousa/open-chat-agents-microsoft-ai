using System.ComponentModel;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.AI;
using OpenChatAgents.Domain.Abstractions;

namespace OpenChatAgents.Infrastructure.BuiltInTools;

/// <summary>
/// Built-in "interface gerada" tool group. As tools não desenham nada: validam, normalizam e devolvem
/// JSON (<c>{"type":"card_list"|"table", ...}</c>) que o frontend reconhece pelo <c>type</c> e renderiza
/// com componentes próprios. Argumentos inválidos viram texto de erro (nunca exceção) para o modelo corrigir.
/// </summary>
public class GenerativeUiToolProvider : IBuiltInToolProvider
{
    public const int MaxCards = 12;
    public const int MaxColumns = 10;
    public const int MaxRows = 50;
    private const int MaxTitle = 200;
    private const int MaxText = 600;
    private const int MaxCell = 300;

    private static readonly JsonSerializerOptions OutputJson = new() { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };

    public string Key => "generative-ui";

    public IReadOnlyList<AITool> GetTools(BuiltInToolContext context) =>
    [
        AIFunctionFactory.Create(ShowCards, new AIFunctionFactoryOptions
        {
            Name = "show_cards",
            Description = "Mostra ao usuário uma lista de cards visuais quando ele PEDE várias opções comparáveis (ex.: hotéis, produtos). " +
                          "Use somente com 2 ou mais itens. NÃO use para perguntas factuais, respostas curtas ou conversa: nesses casos responda apenas com texto. " +
                          "Cada item tem title e, opcionalmente, description, image_url e link {label,url}; só inclua image_url e link se o usuário ou uma fonte real forneceu essas URLs (https) — nunca invente URLs. " +
                          "Se precisar de links ou informação atual (hotéis, produtos), chame search_web antes (ela já mostra os resultados como cards, então nesse caso NÃO chame show_cards) e use somente URLs devolvidas por ela. " +
                          "Máximo 12 itens. Depois de chamar, NÃO repita o conteúdo dos cards em texto: faça no máximo um comentário curto.",
        }),
        AIFunctionFactory.Create(ShowTable, new AIFunctionFactoryOptions
        {
            Name = "show_table",
            Description = "Mostra ao usuário uma tabela quando ele PEDE um comparativo ou dados organizados por atributo (várias linhas e colunas). " +
                          "NÃO use para perguntas factuais ou respostas curtas: nesses casos responda apenas com texto. " +
                          "columns é a lista de nomes das colunas e rows é a lista de linhas, cada linha com um valor por coluna, na mesma ordem. " +
                          "Máximo 10 colunas e 50 linhas. Depois de chamar, NÃO repita a tabela em texto.",
        }),
    ];

    private static string ShowCards(
        [Description("Título opcional acima dos cards")] string? title = null,
        [Description("Lista de 1 a 12 itens. Cada item é um objeto: {\"title\": texto (obrigatório), \"description\": texto, \"image_url\": URL https, \"link\": {\"label\": texto, \"url\": URL https}}")] JsonElement? items = null)
    {
        var list = AsArray(items);
        if (list is null || list.Count == 0)
            return "Erro: 'items' precisa ser uma lista com ao menos 1 item. Chame show_cards de novo com a lista de itens (cada um com 'title').";

        var dropped = 0;
        var result = new List<object>();
        foreach (var raw in list.Take(MaxCards))
        {
            var item = AsObject(raw);
            var itemTitle = item is null ? null : Clean(Str(item.Value, "title"), MaxTitle);
            if (itemTitle is null)
                return $"Erro: o item {result.Count + 1} não tem 'title'. Chame show_cards de novo com um 'title' em todos os itens.";

            var image = HttpsOrNull(Str(item!.Value, "image_url") ?? Str(item.Value, "imageUrl"), ref dropped);

            object? link = null;
            if (Prop(item.Value, "link") is { } linkEl)
            {
                string? label = null, rawUrl = null;
                if (AsObject(linkEl) is { } linkObj)
                {
                    label = Str(linkObj, "label");
                    rawUrl = Str(linkObj, "url");
                }
                else if (linkEl.ValueKind == JsonValueKind.String)
                {
                    rawUrl = linkEl.GetString(); // modelo mandou só a URL
                }
                var url = HttpsOrNull(rawUrl, ref dropped);
                if (url is not null)
                    link = new { label = Clean(label, 60) ?? "Abrir", url };
            }

            result.Add(new { title = itemTitle, description = Clean(Str(item.Value, "description"), MaxText), image_url = image, link });
        }

        return JsonSerializer.Serialize(new
        {
            type = "card_list",
            title = Clean(title, MaxTitle),
            items = result,
            truncated = list.Count > MaxCards ? true : (bool?)null,
            dropped_fields = dropped > 0 ? dropped : (int?)null,
        }, OutputJson);
    }

    private static string ShowTable(
        [Description("Título opcional acima da tabela")] string? title = null,
        [Description("Nomes das colunas: lista de 1 a 10 textos, ex.: [\"Plano\", \"Preço\"]")] JsonElement? columns = null,
        [Description("Linhas: lista de listas, uma lista de valores por linha, na ordem das colunas, ex.: [[\"Básico\", \"R$20\"], [\"Pro\", \"R$50\"]]")] JsonElement? rows = null)
    {
        var colList = AsArray(columns) ?? [];
        var cols = colList.Select(c => Clean(c.ValueKind == JsonValueKind.String ? c.GetString() : c.GetRawText(), 80) ?? "").Take(MaxColumns).ToList();
        if (cols.Count == 0)
            return "Erro: 'columns' precisa ser uma lista com ao menos 1 coluna. Chame show_table de novo com os nomes das colunas e as linhas.";
        var rowList = AsArray(rows);
        if (rowList is null || rowList.Count == 0)
            return "Erro: 'rows' precisa ser uma lista com ao menos 1 linha. Chame show_table de novo com as linhas (uma lista de valores por coluna).";

        var normalized = rowList.Take(MaxRows).Select(row =>
        {
            var cells = (AsArray(row) ?? []).Take(cols.Count).Select(CellText).ToList();
            while (cells.Count < cols.Count) cells.Add("");
            return cells;
        }).ToList();

        return JsonSerializer.Serialize(new
        {
            type = "table",
            title = Clean(title, MaxTitle),
            columns = cols,
            rows = normalized,
            truncated = rowList.Count > MaxRows || colList.Count > MaxColumns ? true : (bool?)null,
        }, OutputJson);
    }

    /// <summary>Modelos pequenos costumam mandar listas/objetos como TEXTO JSON; aceita os dois formatos.</summary>
    private static List<JsonElement>? AsArray(JsonElement? e)
    {
        if (e is null) return null;
        var el = e.Value;
        if (el.ValueKind == JsonValueKind.String && TryParse(el.GetString(), out var parsed)) el = parsed;
        return el.ValueKind == JsonValueKind.Array ? [.. el.EnumerateArray()] : null;
    }

    private static JsonElement? AsObject(JsonElement e)
    {
        if (e.ValueKind == JsonValueKind.String && TryParse(e.GetString(), out var parsed)) e = parsed;
        return e.ValueKind == JsonValueKind.Object ? e : null;
    }

    private static bool TryParse(string? text, out JsonElement element)
    {
        element = default;
        if (string.IsNullOrWhiteSpace(text)) return false;
        try { element = JsonDocument.Parse(text).RootElement.Clone(); return true; }
        catch (JsonException) { return false; }
    }

    private static JsonElement? Prop(JsonElement obj, string name) =>
        obj.ValueKind == JsonValueKind.Object && obj.TryGetProperty(name, out var v) && v.ValueKind != JsonValueKind.Null ? v : null;

    private static string? Str(JsonElement obj, string name) =>
        Prop(obj, name) is { } v ? (v.ValueKind == JsonValueKind.String ? v.GetString() : v.GetRawText()) : null;

    private static string CellText(JsonElement cell) => cell.ValueKind switch
    {
        JsonValueKind.String => Truncate(cell.GetString() ?? "", MaxCell),
        JsonValueKind.Null or JsonValueKind.Undefined => "",
        _ => Truncate(cell.GetRawText(), MaxCell),
    };

    private static string? Clean(string? value, int max)
    {
        var trimmed = value?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : Truncate(trimmed, max);
    }

    private static string Truncate(string value, int max) => value.Length <= max ? value : value[..max] + "…";

    /// <summary>Só aceita URL https absoluta; qualquer outra coisa é descartada e contada.</summary>
    private static string? HttpsOrNull(string? raw, ref int dropped)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        if (Uri.TryCreate(raw.Trim(), UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps && string.IsNullOrEmpty(uri.UserInfo))
            return uri.AbsoluteUri;
        dropped++;
        return null;
    }
}
