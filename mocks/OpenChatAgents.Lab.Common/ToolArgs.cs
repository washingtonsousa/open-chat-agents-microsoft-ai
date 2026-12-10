using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace OpenChatAgents.Lab.Common;

/// <summary>
/// Leitura tolerante dos argumentos das tools. Modelos pequenos mandam números como texto ("150.000"),
/// texto onde se espera número e ids como número: nada disso pode lançar exceção antes do nosso código.
/// Parâmetros das tools são <see cref="JsonElement"/>? justamente para o framework não rejeitar o tipo.
/// </summary>
public static partial class ToolArgs
{
    /// <summary>Teto de itens de qualquer lista devolvida por um mock.</summary>
    public const int MaxItems = 12;

    public const int DefaultItems = 6;

    public static string? ToText(JsonElement? value)
    {
        if (value is not { } v) return null;
        var text = v.ValueKind switch
        {
            JsonValueKind.String => v.GetString(),
            JsonValueKind.Number => v.GetRawText(),
            JsonValueKind.True => "true",
            JsonValueKind.False => "false",
            _ => null,
        };
        text = text?.Trim();
        // modelos pequenos mandam o texto "null"/"none" no lugar de omitir o argumento
        if (string.IsNullOrEmpty(text) || text.ToLowerInvariant() is "null" or "none" or "undefined" or "n/a" or "nan") return null;
        return text;
    }

    public static decimal? ToDecimal(JsonElement? value)
    {
        if (value is not { } v) return null;
        if (v.ValueKind == JsonValueKind.Number) return v.TryGetDecimal(out var n) ? n : null;
        return v.ValueKind == JsonValueKind.String ? ParseDecimal(v.GetString()) : null;
    }

    /// <summary>"150000", "150.000", "R$ 150.000,00", "150,50" e "89.9" viram número; o resto é nulo.</summary>
    public static decimal? ParseDecimal(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        var s = text.Trim().Replace("R$", "", StringComparison.OrdinalIgnoreCase).Replace(" ", "");
        if (s.Length == 0) return null;

        var negative = s.StartsWith('-');
        if (negative) s = s[1..];
        if (s.Length == 0 || !s.All(c => char.IsAsciiDigit(c) || c is '.' or ',')) return null;

        var hasDot = s.Contains('.');
        var hasComma = s.Contains(',');
        if (hasDot && hasComma)
        {
            // o último separador é o decimal; o outro é de milhar
            var decimalSep = s.LastIndexOf(',') > s.LastIndexOf('.') ? ',' : '.';
            var thousandSep = decimalSep == ',' ? '.' : ',';
            s = s.Replace(thousandSep.ToString(), "").Replace(decimalSep, '.');
        }
        else if (hasComma)
        {
            s = s.Count(c => c == ',') == 1 && !ThousandsOnly(s, ',') ? s.Replace(',', '.') : s.Replace(",", "");
        }
        else if (hasDot)
        {
            if (ThousandsOnly(s, '.')) s = s.Replace(".", "");
        }

        if (!decimal.TryParse(s, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var result)) return null;
        return negative ? -result : result;
    }

    // "150.000" e "1.234.567" são milhares (grupos de 3 dígitos); "89.9" e "1.5" são decimais
    private static bool ThousandsOnly(string s, char sep) => ThousandsRegex(sep).IsMatch(s);

    private static Regex ThousandsRegex(char sep) => sep == '.' ? DotThousands() : CommaThousands();

    [GeneratedRegex(@"^\d{1,3}(\.\d{3})+$")]
    private static partial Regex DotThousands();

    [GeneratedRegex(@"^\d{1,3}(,\d{3})+$")]
    private static partial Regex CommaThousands();

    public static int? ToInt(JsonElement? value)
    {
        var d = ToDecimal(value);
        if (d is null) return null;
        return d.Value is < int.MinValue or > int.MaxValue ? null : (int)decimal.Truncate(d.Value);
    }

    /// <summary>Limite pedido, sempre entre 1 e <see cref="MaxItems"/>; ausente ou inválido usa o padrão.</summary>
    public static int ClampLimit(JsonElement? limit, int fallback = DefaultItems)
    {
        var n = ToInt(limit) ?? fallback;
        return Math.Clamp(n, 1, MaxItems);
    }

    /// <summary>Divide "a, b;c" em ids sem vazios e sem repetição, preservando a ordem.</summary>
    public static List<string> ToIdList(JsonElement? value)
    {
        var text = value is { ValueKind: JsonValueKind.Array } arr
            ? string.Join(",", arr.EnumerateArray().Select(e => ToText(e) ?? ""))
            : ToText(value);
        if (text is null) return new List<string>();
        // vírgula/ponto e vírgula/linha separam itens (aceita nomes com espaço, ex.: "Honda Civic, Toyota Corolla");
        // sem esses separadores, uma lista de ids separados por espaço ("car-01 car-02") também funciona
        var parts = text.Split(new[] { ',', ';', '\n' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 1 && parts[0].Contains(' ') && parts[0].Split(' ', StringSplitOptions.RemoveEmptyEntries).All(t => t.Any(char.IsDigit) && t.Contains('-')))
            parts = parts[0].Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}
