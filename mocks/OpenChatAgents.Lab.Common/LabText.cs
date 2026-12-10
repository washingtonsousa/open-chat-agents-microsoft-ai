using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace OpenChatAgents.Lab.Common;

/// <summary>Normalização de texto de busca, dinheiro e serialização dos resultados das tools.</summary>
public static class LabText
{
    /// <summary>Minúsculas e sem acentos, para "automático" casar com "automatico" e "Citroën" com "citroen".</summary>
    public static string Fold(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return "";
        var normalized = text.Trim().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(normalized.Length);
        foreach (var c in normalized)
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(c);
        return sb.ToString().Normalize(NormalizationForm.FormC).ToLowerInvariant();
    }

    /// <summary>True se todas as palavras de <paramref name="query"/> aparecem em <paramref name="haystack"/> (sem acento e caixa).</summary>
    public static bool ContainsAllWords(string haystack, string? query)
    {
        var words = Fold(query).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 0) return true;
        var h = Fold(haystack);
        return words.All(w => h.Contains(w, StringComparison.Ordinal));
    }

    /// <summary>"R$ 139.900" (sem depender da cultura/ICU do contêiner). Só para textos de tabela; o preço dos itens é sempre número.</summary>
    public static string Brl(decimal value)
    {
        var rounded = Math.Round(value, 2, MidpointRounding.AwayFromZero);
        var integer = decimal.Truncate(Math.Abs(rounded)).ToString("N0", CultureInfo.InvariantCulture).Replace(',', '.');
        var cents = Math.Abs(rounded) % 1;
        var sign = rounded < 0 ? "-" : "";
        return cents == 0
            ? $"{sign}R$ {integer}"
            : $"{sign}R$ {integer},{(int)(cents * 100):00}";
    }

    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        DictionaryKeyPolicy = JsonNamingPolicy.SnakeCaseLower,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping, // acentos legíveis para o modelo
    };

    /// <summary>JSON em snake_case, sem nulos e sem escapar acentos: é o texto que o modelo lê e o frontend interpreta.</summary>
    public static string ToJson(object value) => JsonSerializer.Serialize(value, Options);
}
