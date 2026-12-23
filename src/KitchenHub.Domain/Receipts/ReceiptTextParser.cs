using System.Globalization;
using System.Text.RegularExpressions;

namespace KitchenHub.Domain.Receipts;

/// <summary>
/// Heuristic parser for pasted grocery receipt text.
/// Designed for US-style receipts; review-before-import is expected.
/// </summary>
public static partial class ReceiptTextParser
{
    private static readonly HashSet<string> SkipKeywords = new(StringComparer.OrdinalIgnoreCase)
    {
        "total", "subtotal", "sub total", "tax", "sales tax", "change", "cash", "credit",
        "debit", "visa", "mastercard", "amex", "discover", "balance", "amount due",
        "thank you", "thanks", "receipt", "cashier", "register", "store",
        "tel", "phone", "www", "http", "member", "rewards", "savings", "discount",
        "coupon", "payment", "paid", "amount due", "auth", "approval",
        "chip", "welcome", "hours", "manager"
    };

    public static ReceiptParseResult Parse(string? receiptText)
    {
        if (string.IsNullOrWhiteSpace(receiptText))
        {
            return new ReceiptParseResult();
        }

        var lines = new List<ParsedReceiptLine>();
        var skipped = new List<string>();

        foreach (var raw in receiptText.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'))
        {
            var line = raw.Trim();
            if (line.Length == 0)
            {
                continue;
            }

            if (ShouldSkip(line))
            {
                skipped.Add(line);
                continue;
            }

            if (TryParseLine(line, out var parsed))
            {
                lines.Add(parsed);
            }
            else
            {
                skipped.Add(line);
            }
        }

        return new ReceiptParseResult
        {
            Lines = lines,
            SkippedLines = skipped
        };
    }

    private static bool ShouldSkip(string line)
    {
        if (line.Length < 2)
        {
            return true;
        }

        // Mostly symbols / separators
        if (SeparatorOnly().IsMatch(line))
        {
            return true;
        }

        // Pure numbers, times, dates
        if (DateOrTimeOnly().IsMatch(line) || CurrencyOnly().IsMatch(line))
        {
            return true;
        }

        var lower = line.ToLowerInvariant();
        foreach (var keyword in SkipKeywords)
        {
            if (lower.Contains(keyword, StringComparison.Ordinal))
            {
                // Allow item names that happen to contain a keyword only if they look like product + price.
                if (HasTrailingPrice(line) && !LooksLikeFooter(lower, keyword))
                {
                    continue;
                }

                return true;
            }
        }

        return false;
    }

    private static bool LooksLikeFooter(string lower, string keyword) =>
        keyword is "total" or "tax" or "subtotal" or "sub total" or "change" or "balance" or "amount due"
        || lower.StartsWith(keyword, StringComparison.Ordinal);

    private static bool TryParseLine(string line, out ParsedReceiptLine parsed)
    {
        parsed = null!;

        // Pattern: "2x Milk 3.49" or "2 X Eggs $4.99"
        var qtyPrefix = QtyPrefix().Match(line);
        if (qtyPrefix.Success)
        {
            var rest = qtyPrefix.Groups["rest"].Value.Trim();
            if (!TrySplitNameAndPrice(rest, out var name, out var price))
            {
                return false;
            }

            var qty = ParseDecimal(qtyPrefix.Groups["qty"].Value);
            (name, var unit, var adjustedQty) = ExtractUnit(name, qty);
            parsed = Create(line, name, adjustedQty, unit, price, confidence: 0.85);
            return IsPlausibleName(name);
        }

        // Pattern: "2 BANANAS 1.98" (integer qty, no x)
        var qtySpace = QtySpacePrefix().Match(line);
        if (qtySpace.Success)
        {
            var rest = qtySpace.Groups["rest"].Value.Trim();
            if (TrySplitNameAndPrice(rest, out var name, out var price) && IsPlausibleName(name))
            {
                var qty = ParseDecimal(qtySpace.Groups["qty"].Value);
                (name, var unit, var adjustedQty) = ExtractUnit(name, qty);
                parsed = Create(line, name, adjustedQty, unit, price, confidence: 0.8);
                return true;
            }
        }

        // Pattern: "0.54 lb @ 2.99/lb GROUND BEEF" or "BANANAS 1.24 lb @ 0.59/lb"
        var weighted = WeightedItem().Match(line);
        if (weighted.Success)
        {
            var qty = ParseDecimal(weighted.Groups["qty"].Value);
            var unit = NormalizeUnit(weighted.Groups["unit"].Value);
            var name = weighted.Groups["name"].Value.Trim();
            decimal? price = weighted.Groups["price"].Success
                ? ParseDecimal(weighted.Groups["price"].Value)
                : null;

            if (string.IsNullOrWhiteSpace(name) && TrySplitNameAndPrice(line, out name, out price))
            {
                // fallback handled below
            }

            if (!string.IsNullOrWhiteSpace(name))
            {
                parsed = Create(line, CleanName(name), qty, unit, price, confidence: 0.8);
                return IsPlausibleName(parsed.Name);
            }
        }

        // Pattern: "GROUND BEEF 0.54 lb 1.61"
        var nameThenWeight = NameThenWeight().Match(line);
        if (nameThenWeight.Success)
        {
            var name = CleanName(nameThenWeight.Groups["name"].Value);
            var qty = ParseDecimal(nameThenWeight.Groups["qty"].Value);
            var unit = NormalizeUnit(nameThenWeight.Groups["unit"].Value);
            decimal? price = nameThenWeight.Groups["price"].Success
                ? ParseDecimal(nameThenWeight.Groups["price"].Value)
                : null;

            parsed = Create(line, name, qty, unit, price, confidence: 0.85);
            return IsPlausibleName(name);
        }

        // Default: "ITEM NAME 3.49" or "ITEM NAME $3.49 T"
        if (TrySplitNameAndPrice(line, out var defaultName, out var defaultPrice))
        {
            (defaultName, var unit, var qty) = ExtractUnit(defaultName, 1m);
            var confidence = defaultPrice.HasValue ? 0.75 : 0.55;
            parsed = Create(line, defaultName, qty, unit, defaultPrice, confidence);
            return IsPlausibleName(defaultName);
        }

        // Last resort: whole line as name, qty 1
        var cleaned = CleanName(line);
        if (IsPlausibleName(cleaned) && cleaned.Any(char.IsLetter))
        {
            parsed = Create(line, cleaned, 1, "each", null, confidence: 0.4);
            return true;
        }

        return false;
    }

    private static ParsedReceiptLine Create(
        string raw,
        string name,
        decimal quantity,
        string unit,
        decimal? lineTotal,
        double confidence) =>
        new()
        {
            RawText = raw,
            Name = name,
            Quantity = quantity <= 0 ? 1 : quantity,
            Unit = unit,
            LineTotal = lineTotal,
            Confidence = confidence,
            Include = confidence >= 0.5
        };

    private static bool TrySplitNameAndPrice(string text, out string name, out decimal? price)
    {
        name = text;
        price = null;

        var match = TrailingPrice().Match(text);
        if (!match.Success)
        {
            name = CleanName(text);
            return name.Length >= 2 && name.Any(char.IsLetter);
        }

        name = CleanName(text[..match.Index]);
        price = ParseDecimal(match.Groups["price"].Value);
        return name.Length >= 2 && name.Any(char.IsLetter);
    }

    private static bool HasTrailingPrice(string line) => TrailingPrice().IsMatch(line);

    private static (string Name, string Unit, decimal Quantity) ExtractUnit(string name, decimal quantity)
    {
        var match = EmbeddedUnit().Match(name);
        if (!match.Success)
        {
            return (CleanName(name), "each", quantity);
        }

        var unit = NormalizeUnit(match.Groups["unit"].Value);
        var cleaned = CleanName(EmbeddedUnit().Replace(name, " "));
        if (match.Groups["qty"].Success)
        {
            quantity = ParseDecimal(match.Groups["qty"].Value);
        }

        return (cleaned, unit, quantity);
    }

    private static string NormalizeUnit(string unit) => unit.ToLowerInvariant() switch
    {
        "pound" or "pounds" or "lb" or "lbs" => "lb",
        "ounce" or "ounces" or "oz" => "oz",
        "kilogram" or "kilograms" or "kg" => "kg",
        "gram" or "grams" or "g" => "g",
        "gallon" or "gallons" or "gal" => "gal",
        "liter" or "litre" or "liters" or "litres" or "l" => "L",
        "milliliter" or "millilitre" or "ml" => "ml",
        "ct" or "count" or "ea" or "each" => "each",
        _ => unit.ToLowerInvariant()
    };

    private static string CleanName(string name)
    {
        name = TrailingTaxFlag().Replace(name, "");
        name = LeadingSku().Replace(name, "");
        name = Regex.Replace(name, @"\s{2,}", " ").Trim(' ', '-', '*', '.', ',');
        return CultureInfo.InvariantCulture.TextInfo.ToTitleCase(name.ToLowerInvariant());
    }

    private static bool IsPlausibleName(string name) =>
        name.Length is >= 2 and <= 200 && name.Any(char.IsLetter);

    private static decimal ParseDecimal(string value) =>
        decimal.Parse(value, NumberStyles.Number, CultureInfo.InvariantCulture);

    [GeneratedRegex(@"^[-*=_.\s]+$")]
    private static partial Regex SeparatorOnly();

    [GeneratedRegex(@"^(\d{1,2}[/:.-]\d{1,2}([/:.-]\d{2,4})?|\d{1,2}:\d{2}(\s*[ap]m)?)$", RegexOptions.IgnoreCase)]
    private static partial Regex DateOrTimeOnly();

    [GeneratedRegex(@"^\$?\d+\.\d{2}$")]
    private static partial Regex CurrencyOnly();

    [GeneratedRegex(@"^(?<qty>\d+(\.\d+)?)\s*[xX×]\s*(?<rest>.+)$")]
    private static partial Regex QtyPrefix();

    [GeneratedRegex(@"^(?<qty>\d+)\s+(?<rest>[A-Za-z].+)$")]
    private static partial Regex QtySpacePrefix();

    [GeneratedRegex(@"(?<qty>\d+(\.\d+)?)\s*(?<unit>lb|lbs|oz|kg|g)\b(?:\s*@\s*\$?(?<price>\d+\.\d{2})\s*/\s*\k<unit>)?\s*(?<name>[A-Za-z].*)?", RegexOptions.IgnoreCase)]
    private static partial Regex WeightedItem();

    [GeneratedRegex(@"^(?<name>.+?)\s+(?<qty>\d+(\.\d+)?)\s*(?<unit>lb|lbs|oz|kg|g)\b(?:\s+\$?(?<price>\d+\.\d{2}))?\s*$", RegexOptions.IgnoreCase)]
    private static partial Regex NameThenWeight();

    [GeneratedRegex(@"\$?(?<price>\d+\.\d{2})\s*[A-Za-z]?\s*$")]
    private static partial Regex TrailingPrice();

    [GeneratedRegex(@"\b(?:(?<qty>\d+(\.\d+)?)\s*)?(?<unit>lb|lbs|oz|kg|g|gal|gallon|gallons|ml|l|ct|ea)\b", RegexOptions.IgnoreCase)]
    private static partial Regex EmbeddedUnit();

    [GeneratedRegex(@"\s+[TFN]$", RegexOptions.IgnoreCase)]
    private static partial Regex TrailingTaxFlag();

    [GeneratedRegex(@"^\d{4,}\s+")]
    private static partial Regex LeadingSku();
}
