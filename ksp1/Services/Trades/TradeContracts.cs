using System.Globalization;
using System.Text.Json;

namespace ksp1.Services.Trades
{
    public sealed class TradeQuestion
    {
        public required string Key { get; init; }
        public required string Label { get; init; }
        public required string Unit { get; init; }
        public string Placeholder { get; init; } = "";
        public string Hint { get; init; } = "";
    }

    public sealed class TradeStockItem
    {
        public required string Name { get; init; }
        public required string Unit { get; init; }
    }

    public sealed class TradeLedger
    {
        public decimal MusteriAlacak { get; init; }
        public decimal TedarikciBorc { get; init; }
        public decimal AylikGider { get; init; }
        public decimal AylikSatis { get; init; }
        public decimal AylikAlis { get; init; }
        public int AktifCari { get; init; }
    }

    public sealed class TradeMetric
    {
        public required string Label { get; init; }
        public required string Value { get; init; }
        public required string Hint { get; init; }
    }

    public sealed class TradeInsight
    {
        public required string TradeName { get; init; }
        public required string Headline { get; init; }
        public required string Formula { get; init; }
        public required string Morning { get; init; }
        public required string PeopleLabel { get; init; }
        public required string FirmLabel { get; init; }
        public required string SupplierLabel { get; init; }
        public required IReadOnlyList<TradeMetric> Metrics { get; init; }
    }

    public interface ITradeProfile
    {
        string Code { get; }
        string Name { get; }
        string Tagline { get; }
        string Accent { get; }
        string Soft { get; }
        string Icon { get; }
        string Pitch { get; }
        string Formula { get; }
        string Promise { get; }
        string Morning { get; }
        string PeopleLabel { get; }
        string FirmLabel { get; }
        string SupplierLabel { get; }
        string ExampleAmount { get; }
        string ExampleCaption { get; }
        string ExampleDetail { get; }
        IReadOnlyList<string> Focus { get; }
        IReadOnlyList<string> Groups { get; }
        IReadOnlyList<string> Jobs { get; }
        IReadOnlyList<TradeQuestion> Questions { get; }
        IReadOnlyList<TradeStockItem> StockItems { get; }
        TradeInsight Calculate(TradeLedger ledger, IReadOnlyDictionary<string, decimal> answers);
    }

    public interface ITradeCatalog
    {
        IReadOnlyList<ITradeProfile> All { get; }
        ITradeProfile? Find(string? code);
    }

    public static class TradeAnswers
    {
        public static Dictionary<string, decimal> Read(string? json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
            }

            try
            {
                var parsed = JsonSerializer.Deserialize<Dictionary<string, decimal>>(json);
                return parsed == null
                    ? new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase)
                    : new Dictionary<string, decimal>(parsed, StringComparer.OrdinalIgnoreCase);
            }
            catch (JsonException)
            {
                return new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
            }
        }

        public static string Write(IReadOnlyDictionary<string, decimal> answers)
        {
            return JsonSerializer.Serialize(answers);
        }

        public static bool TryParse(string? raw, out decimal value)
        {
            raw = raw?.Trim().Replace(" ", "") ?? "";
            if (decimal.TryParse(raw, NumberStyles.Number, new CultureInfo("tr-TR"), out value))
            {
                return true;
            }

            return decimal.TryParse(raw.Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out value);
        }
    }

    internal static class TradeMath
    {
        private static readonly CultureInfo Turkish = new("tr-TR");

        public static decimal Answer(IReadOnlyDictionary<string, decimal> answers, string key)
        {
            return answers.TryGetValue(key, out var value) ? value : 0m;
        }

        public static decimal SafeDivide(decimal numerator, decimal denominator)
        {
            return denominator == 0 ? 0 : numerator / denominator;
        }

        public static string Money(decimal value)
        {
            return value.ToString("N0", Turkish) + " TL";
        }

        public static string Percent(decimal value)
        {
            return value.ToString("N1", Turkish) + "%";
        }

        public static string Number(decimal value, string unit)
        {
            return value.ToString("N1", Turkish) + " " + unit;
        }

        public static decimal Ratio(IReadOnlyDictionary<string, decimal> answers, string key)
        {
            var value = Answer(answers, key);
            if (value < 0)
            {
                return 0;
            }

            if (value > 100)
            {
                return 1;
            }

            return value / 100m;
        }
    }
}
