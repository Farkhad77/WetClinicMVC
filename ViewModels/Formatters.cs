namespace WetClinicMVC.ViewModels;

/// <summary>Display helpers for the views (presentation only, no business rules).</summary>
public static class Formatters
{
    public static string Money(decimal value) => $"{value:N2} ₺";

    public static string Age(DateOnly birthDate, DateOnly today)
    {
        var months = (today.Year - birthDate.Year) * 12 + today.Month - birthDate.Month - (today.Day < birthDate.Day ? 1 : 0);
        if (months < 0) months = 0;

        if (months < 12)
            return months == 1 ? "1 month" : $"{months} months";

        var years = months / 12;
        var rest = months % 12;
        var y = years == 1 ? "1 year" : $"{years} years";
        return rest == 0 ? y : $"{y} {rest} mo";
    }
}
