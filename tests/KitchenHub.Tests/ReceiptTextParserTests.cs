using KitchenHub.Domain.Receipts;

namespace KitchenHub.Tests;

public class ReceiptTextParserTests
{
    [Fact]
    public void Parse_Empty_ReturnsNoLines()
    {
        var result = ReceiptTextParser.Parse("  \n  ");
        Assert.Empty(result.Lines);
    }

    [Fact]
    public void Parse_SkipsTotalsAndTax()
    {
        var text = """
            MILK 3.49
            SUBTOTAL 3.49
            TAX 0.28
            TOTAL 3.77
            """;

        var result = ReceiptTextParser.Parse(text);

        Assert.Single(result.Lines);
        Assert.Equal("Milk", result.Lines[0].Name);
        Assert.Contains(result.SkippedLines, s => s.Contains("TOTAL", StringComparison.OrdinalIgnoreCase));
    }

    [Theory]
    [InlineData("2x Eggs 4.99", "Eggs", 2, "each")]
    [InlineData("2 BANANAS 1.98", "Bananas", 2, "each")]
    [InlineData("ORGANIC MILK 1GAL 4.29", "Organic Milk", 1, "gal")]
    public void Parse_CommonItemLines(string line, string expectedName, decimal expectedQty, string expectedUnit)
    {
        var result = ReceiptTextParser.Parse(line);
        var item = Assert.Single(result.Lines);
        Assert.Equal(expectedName, item.Name);
        Assert.Equal(expectedQty, item.Quantity);
        Assert.Equal(expectedUnit, item.Unit);
    }

    [Fact]
    public void Parse_WeightedProduceLine()
    {
        var result = ReceiptTextParser.Parse("BANANAS 1.24 lb 0.73");
        var item = Assert.Single(result.Lines);
        Assert.Equal("Bananas", item.Name);
        Assert.Equal(1.24m, item.Quantity);
        Assert.Equal("lb", item.Unit);
        Assert.Equal(0.73m, item.LineTotal);
    }

    [Fact]
    public void Parse_SampleReceipt_FindsMultipleItems()
    {
        var text = """
            FRESH MART
            123 Main St
            ------------------------------------------------------------
            2x Large Eggs 4.99
            WHOLE MILK 3.49
            BANANAS 1.24 lb 0.73
            0047123 BREAD WHEAT 2.89
            SUBTOTAL 12.10
            TAX 0.97
            TOTAL 13.07
            THANK YOU
            """;

        var result = ReceiptTextParser.Parse(text);

        Assert.True(result.Lines.Count >= 3);
        Assert.Contains(result.Lines, l => l.Name.Contains("Egg", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(result.Lines, l => l.Name.Contains("Milk", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(result.Lines, l => l.Name.Contains("Banana", StringComparison.OrdinalIgnoreCase));
    }
}
