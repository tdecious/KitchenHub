using KitchenHub.Domain;

namespace KitchenHub.Tests;

public class GroceryExpirationTests
{
    private static readonly DateOnly Today = new(2026, 5, 28);

    [Fact]
    public void GetStatus_WhenNoExpirationDate_ReturnsNoDate()
    {
        Assert.Equal(ExpirationStatus.NoDate, GroceryExpiration.GetStatus(null, Today));
    }

    [Theory]
    [InlineData(-1, ExpirationStatus.Expired)]
    [InlineData(-10, ExpirationStatus.Expired)]
    public void GetStatus_WhenBeforeToday_ReturnsExpired(int daysFromToday, ExpirationStatus expected)
    {
        var expires = Today.AddDays(daysFromToday);
        Assert.Equal(expected, GroceryExpiration.GetStatus(expires, Today));
    }

    [Theory]
    [InlineData(0, ExpirationStatus.ExpiringSoon)]
    [InlineData(1, ExpirationStatus.ExpiringSoon)]
    [InlineData(7, ExpirationStatus.ExpiringSoon)]
    public void GetStatus_WhenWithinDefaultWarnWindow_ReturnsExpiringSoon(int daysFromToday, ExpirationStatus expected)
    {
        var expires = Today.AddDays(daysFromToday);
        Assert.Equal(expected, GroceryExpiration.GetStatus(expires, Today));
    }

    [Theory]
    [InlineData(8)]
    [InlineData(30)]
    public void GetStatus_WhenBeyondWarnWindow_ReturnsOk(int daysFromToday)
    {
        var expires = Today.AddDays(daysFromToday);
        Assert.Equal(ExpirationStatus.Ok, GroceryExpiration.GetStatus(expires, Today));
    }

    [Fact]
    public void GetStatus_RespectsCustomWarnDays()
    {
        var expires = Today.AddDays(3);
        Assert.Equal(ExpirationStatus.Ok, GroceryExpiration.GetStatus(expires, Today, warnDays: 2));
        Assert.Equal(ExpirationStatus.ExpiringSoon, GroceryExpiration.GetStatus(expires, Today, warnDays: 3));
    }

    [Fact]
    public void DaysUntil_WhenNoDate_ReturnsNull()
    {
        Assert.Null(GroceryExpiration.DaysUntil(null, Today));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 1)]
    [InlineData(-3, -3)]
    public void DaysUntil_ReturnsDifferenceFromToday(int daysFromToday, int expectedDays)
    {
        var expires = Today.AddDays(daysFromToday);
        Assert.Equal(expectedDays, GroceryExpiration.DaysUntil(expires, Today));
    }
}
