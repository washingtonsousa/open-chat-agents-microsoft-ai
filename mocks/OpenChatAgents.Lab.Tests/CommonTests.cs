using System.Text.Json;
using OpenChatAgents.Lab.Common;

namespace OpenChatAgents.Lab.Tests;

public class ToolArgsTests
{
    private static JsonElement J(string json) => JsonDocument.Parse(json).RootElement.Clone();

    [Theory]
    [InlineData("150000", 150000)]
    [InlineData("150.000", 150000)]
    [InlineData("1.234.567", 1234567)]
    [InlineData("R$ 150.000,00", 150000)]
    [InlineData("150,50", 150.5)]
    [InlineData("89.9", 89.9)]
    [InlineData("1,234,567", 1234567)]
    [InlineData("  300 ", 300)]
    [InlineData("-20", -20)]
    public void ParseDecimal_accepts_common_formats(string input, double expected) =>
        Assert.Equal((decimal)expected, ToolArgs.ParseDecimal(input));

    [Theory]
    [InlineData("barato")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("12abc")]
    [InlineData("R$")]
    [InlineData(null)]
    public void ParseDecimal_treats_invalid_as_absent(string? input) => Assert.Null(ToolArgs.ParseDecimal(input));

    [Fact]
    public void ToDecimal_handles_number_string_and_garbage_json()
    {
        Assert.Equal(150000m, ToolArgs.ToDecimal(J("150000")));
        Assert.Equal(150000m, ToolArgs.ToDecimal(J("\"150.000\"")));
        Assert.Null(ToolArgs.ToDecimal(J("\"barato\"")));
        Assert.Null(ToolArgs.ToDecimal(J("true")));
        Assert.Null(ToolArgs.ToDecimal(J("[1,2]")));
        Assert.Null(ToolArgs.ToDecimal(null));
    }

    [Fact]
    public void ToText_accepts_numbers_as_ids_and_drops_empty()
    {
        Assert.Equal("12", ToolArgs.ToText(J("12")));
        Assert.Equal("car-1", ToolArgs.ToText(J("\" car-1 \"")));
        Assert.Null(ToolArgs.ToText(J("\"  \"")));
        Assert.Null(ToolArgs.ToText(J("null")));
        Assert.Null(ToolArgs.ToText(null));
    }

    [Theory]
    [InlineData(null, 6)]
    [InlineData("\"abc\"", 6)]
    [InlineData("3", 3)]
    [InlineData("\"4\"", 4)]
    [InlineData("0", 1)]
    [InlineData("-5", 1)]
    [InlineData("999", ToolArgs.MaxItems)]
    public void ClampLimit_is_always_within_bounds(string? json, int expected) =>
        Assert.Equal(expected, ToolArgs.ClampLimit(json is null ? null : J(json)));

    [Theory]
    [InlineData("null")]
    [InlineData("None")]
    [InlineData("undefined")]
    public void ToText_treats_textual_null_as_missing(string raw) => Assert.Null(ToolArgs.ToText(J($"\"{raw}\"")));

    [Fact]
    public void ToIdList_keeps_names_with_spaces_and_still_splits_space_separated_ids()
    {
        Assert.Equal(new[] { "Honda Civic", "Toyota Corolla" }, ToolArgs.ToIdList(J("\"Honda Civic, Toyota Corolla\"")));
        Assert.Equal(new[] { "car-01", "car-02" }, ToolArgs.ToIdList(J("\"car-01 car-02\"")));
    }

    [Fact]
    public void ToIdList_splits_dedups_and_accepts_arrays()
    {
        Assert.Equal(new[] { "a", "b", "c" }, ToolArgs.ToIdList(J("\"a, b;c, A\"")));
        Assert.Equal(new[] { "a", "b" }, ToolArgs.ToIdList(J("[\"a\",\"b\"]")));
        Assert.Empty(ToolArgs.ToIdList(null));
        Assert.Empty(ToolArgs.ToIdList(J("\" , \"")));
    }
}

public class FinancingCalculatorTests
{
    [Fact]
    public void Known_case_matches_price_table()
    {
        // 80.000 financiados, 48x a 1,49% a.m.: parcela = 80000*i/(1-(1+i)^-48)
        var (r, err) = FinancingCalculator.Simulate(100_000m, 20_000m, 48);
        Assert.Null(err);
        Assert.NotNull(r);
        Assert.Equal(80_000m, r!.Financed);
        Assert.Equal(1.49m, r.MonthlyRatePercent);
        var i = 0.0149;
        var expected = Math.Round((decimal)(80000 * i / (1 - Math.Pow(1 + i, -48))), 2);
        Assert.Equal(expected, r.Installment);
        Assert.Equal(expected * 48, r.TotalPaid);
        Assert.InRange(r.Installment, 2300m, 2400m); // sanidade: ~R$ 2.3xx
    }

    [Fact]
    public void Same_input_gives_same_output()
    {
        var a = FinancingCalculator.Simulate(89_900m, 15_000m, 36).Result;
        var b = FinancingCalculator.Simulate(89_900m, 15_000m, 36).Result;
        Assert.Equal(a, b);
    }

    [Fact]
    public void Zero_down_payment_is_allowed() =>
        Assert.NotNull(FinancingCalculator.Simulate(50_000m, 0m, 24).Result);

    [Theory]
    [InlineData(-1, 48)]       // entrada negativa
    [InlineData(100_000, 48)]  // entrada igual ao preço
    [InlineData(120_000, 48)]  // entrada maior que o preço
    [InlineData(10_000, 5)]    // prazo abaixo do mínimo
    [InlineData(10_000, 73)]   // prazo acima do máximo
    [InlineData(10_000, 0)]
    public void Invalid_inputs_return_error_text_without_throwing(int down, int months)
    {
        var (r, err) = FinancingCalculator.Simulate(100_000m, down, months);
        Assert.Null(r);
        Assert.StartsWith("Erro:", err);
    }

    [Theory]
    [InlineData(6)]
    [InlineData(72)]
    public void Boundary_terms_are_accepted(int months) =>
        Assert.NotNull(FinancingCalculator.Simulate(100_000m, 10_000m, months).Result);

    [Fact]
    public void Invalid_price_returns_error() =>
        Assert.StartsWith("Erro:", FinancingCalculator.Simulate(0m, 0m, 12).Error);
}

public class LabTextTests
{
    [Theory]
    [InlineData("Automático", "automatico")]
    [InlineData("  Citroën C3 ", "citroen c3")]
    [InlineData("SÃO PAULO", "sao paulo")]
    [InlineData(null, "")]
    public void Fold_removes_accents_and_case(string? input, string expected) => Assert.Equal(expected, LabText.Fold(input));

    [Fact]
    public void ContainsAllWords_matches_every_word_ignoring_accents()
    {
        Assert.True(LabText.ContainsAllWords("Toyota Corolla XEi automático", "corolla automatico"));
        Assert.False(LabText.ContainsAllWords("Toyota Corolla", "corolla honda"));
        Assert.True(LabText.ContainsAllWords("qualquer", null));
        Assert.True(LabText.ContainsAllWords("qualquer", "  "));
    }

    [Theory]
    [InlineData(139900, "R$ 139.900")]
    [InlineData(0, "R$ 0")]
    [InlineData(1234567.5, "R$ 1.234.567,50")]
    [InlineData(89.9, "R$ 89,90")]
    public void Brl_formats_without_culture(double value, string expected) => Assert.Equal(expected, LabText.Brl((decimal)value));

    [Fact]
    public void ToJson_is_snake_case_without_nulls_and_keeps_accents()
    {
        var json = LabText.ToJson(new { TotalItems = 2, Nome = "Câmbio automático", Missing = (string?)null });
        Assert.Equal("{\"total_items\":2,\"nome\":\"Câmbio automático\"}", json);
    }
}
