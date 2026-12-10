using System.Text;
using System.Text.Json;

namespace OpenChatAgents.Application.Services;

public record ParsedSkill(string Name, string Description, string Content);

/// <summary>
/// Pure SKILL.md reader/writer: YAML frontmatter (name, description) followed by the markdown body.
/// Reads plain, single/double-quoted and block (| and &gt;) scalars; always writes the description
/// double-quoted so colons, quotes and newlines round-trip.
/// </summary>
public static class SkillMarkdown
{
    public static string Serialize(string name, string description, string content)
    {
        var sb = new StringBuilder();
        sb.Append("---\n");
        sb.Append("name: ").Append(Quote(name)).Append('\n');
        sb.Append("description: ").Append(Quote(description)).Append('\n');
        sb.Append("---\n\n");
        sb.Append(content);
        if (!content.EndsWith('\n')) sb.Append('\n');
        return sb.ToString();
    }

    /// <summary>Parses a SKILL.md; throws <see cref="FormatException"/> with a user-facing message when invalid.</summary>
    public static ParsedSkill Parse(string text)
    {
        text = text.TrimStart('﻿').Replace("\r\n", "\n");
        if (text.Contains('\0'))
            throw new FormatException("O arquivo não é texto markdown válido.");

        var lines = text.Split('\n');
        if (lines.Length == 0 || lines[0].Trim() != "---")
            throw new FormatException("O SKILL.md precisa começar com um bloco de frontmatter (---) contendo 'name'.");

        var end = -1;
        for (var i = 1; i < lines.Length; i++)
        {
            if (lines[i].Trim() == "---") { end = i; break; }
        }
        if (end < 0)
            throw new FormatException("O frontmatter do SKILL.md não foi fechado com '---'.");

        var fields = ParseFrontmatter(lines[1..end]);
        if (!fields.TryGetValue("name", out var name) || string.IsNullOrWhiteSpace(name))
            throw new FormatException("O frontmatter do SKILL.md não tem o campo 'name'.");

        fields.TryGetValue("description", out var description);
        var body = string.Join('\n', lines[(end + 1)..]).Trim('\n');
        if (string.IsNullOrWhiteSpace(body))
            throw new FormatException("O SKILL.md não tem conteúdo depois do frontmatter.");

        return new ParsedSkill(name.Trim(), (description ?? string.Empty).Trim(), body);
    }

    private static Dictionary<string, string> ParseFrontmatter(string[] lines)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            if (string.IsNullOrWhiteSpace(line) || line.TrimStart().StartsWith('#') || char.IsWhiteSpace(line[0]))
                continue;

            var colon = line.IndexOf(':');
            if (colon <= 0) continue;

            var key = line[..colon].Trim();
            var raw = line[(colon + 1)..].Trim();

            if (raw is "|" or ">" or "|-" or ">-" or "|+" or ">+")
            {
                var folded = raw[0] == '>';
                var block = new List<string>();
                while (i + 1 < lines.Length && (lines[i + 1].Length == 0 || char.IsWhiteSpace(lines[i + 1][0])))
                    block.Add(lines[++i].Trim());
                result[key] = (folded ? string.Join(' ', block.Where(b => b.Length > 0)) : string.Join('\n', block)).Trim();
            }
            else if (raw.Length >= 2 && raw[0] == '"' && raw[^1] == '"')
            {
                try { result[key] = JsonSerializer.Deserialize<string>(raw) ?? string.Empty; }
                catch (JsonException) { throw new FormatException($"Valor inválido no campo '{key}' do frontmatter."); }
            }
            else if (raw.Length >= 2 && raw[0] == '\'' && raw[^1] == '\'')
            {
                result[key] = raw[1..^1].Replace("''", "'");
            }
            else
            {
                result[key] = raw;
            }
        }
        return result;
    }

    private static string Quote(string value) => JsonSerializer.Serialize(
        value, new JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
}
