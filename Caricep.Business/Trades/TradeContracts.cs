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
}
