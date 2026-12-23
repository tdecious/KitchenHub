namespace KitchenHub.Domain;

public enum ExpirationStatus
{
    NoDate,
    Ok,
    ExpiringSoon,
    Expired
}

public static class GroceryExpiration
{
    public const int DefaultWarnDays = 7;

    public static ExpirationStatus GetStatus(DateOnly? expiresOn, DateOnly? today = null, int warnDays = DefaultWarnDays)
    {
        if (expiresOn is null)
        {
            return ExpirationStatus.NoDate;
        }

        var d = today ?? DateOnly.FromDateTime(DateTime.Today);
        if (expiresOn.Value < d)
        {
            return ExpirationStatus.Expired;
        }

        if (expiresOn.Value <= d.AddDays(warnDays))
        {
            return ExpirationStatus.ExpiringSoon;
        }

        return ExpirationStatus.Ok;
    }

    public static int? DaysUntil(DateOnly? expiresOn, DateOnly? today = null)
    {
        if (expiresOn is null)
        {
            return null;
        }

        return expiresOn.Value.DayNumber - (today ?? DateOnly.FromDateTime(DateTime.Today)).DayNumber;
    }
}
