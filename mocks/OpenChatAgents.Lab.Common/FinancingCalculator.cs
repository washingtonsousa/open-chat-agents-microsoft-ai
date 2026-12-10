namespace OpenChatAgents.Lab.Common;

public sealed record FinancingResult(
    decimal Price,
    decimal DownPayment,
    decimal Financed,
    int Months,
    decimal MonthlyRatePercent,
    decimal Installment,
    decimal TotalPaid);

/// <summary>Financiamento pela tabela Price com taxa mensal fixa do mock, determinístico e arredondado a centavos.</summary>
public static class FinancingCalculator
{
    /// <summary>1,49% ao mês, documentado como parte do mock (não é uma taxa de mercado).</summary>
    public const decimal MonthlyRate = 0.0149m;

    public const int MinMonths = 6;
    public const int MaxMonths = 72;

    /// <summary>Devolve o resultado ou uma mensagem de erro em texto (nunca lança) para o modelo corrigir.</summary>
    public static (FinancingResult? Result, string? Error) Simulate(decimal price, decimal downPayment, int months)
    {
        if (price <= 0) return (null, "Erro: o preço do veículo é inválido.");
        if (downPayment < 0) return (null, "Erro: a entrada não pode ser negativa.");
        if (downPayment >= price)
            return (null, $"Erro: a entrada ({downPayment:0.##}) deve ser menor que o preço ({price:0.##}); não há o que financiar.");
        if (months is < MinMonths or > MaxMonths)
            return (null, $"Erro: o número de parcelas deve ficar entre {MinMonths} e {MaxMonths}.");

        var financed = price - downPayment;
        var i = (double)MonthlyRate;
        var pmt = (double)financed * i / (1 - Math.Pow(1 + i, -months));
        var installment = Math.Round((decimal)pmt, 2, MidpointRounding.AwayFromZero);
        var total = installment * months;
        return (new FinancingResult(price, downPayment, financed, months, MonthlyRate * 100m, installment, total), null);
    }
}
