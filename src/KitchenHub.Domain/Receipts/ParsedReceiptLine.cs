namespace KitchenHub.Domain.Receipts;

public sealed class ReceiptParseResult
{
    public IReadOnlyList<ParsedReceiptLine> Lines { get; init; } = [];
    public IReadOnlyList<string> SkippedLines { get; init; } = [];
}

public sealed class ParsedReceiptLine
{
    public required string RawText { get; init; }
    public required string Name { get; set; }
    public decimal Quantity { get; set; } = 1;
    public string Unit { get; set; } = "each";
    public decimal? UnitPrice { get; set; }
    public decimal? LineTotal { get; set; }

    /// <summary>0–1. Used to highlight uncertain lines in the review UI.</summary>
    public double Confidence { get; set; }

    public bool Include { get; set; } = true;
}
