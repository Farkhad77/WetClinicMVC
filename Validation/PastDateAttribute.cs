using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace WetClinicMVC.Validation;

/// <summary>
/// A date that is today or earlier, and not more than <see cref="MaxYearsAgo"/> years ago
/// (birth dates, vaccination dates). Checked on the server and, through validation-extras.js, in the browser.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public class PastDateAttribute : ValidationAttribute, IClientModelValidator
{
    public int MaxYearsAgo { get; set; } = 60;

    public PastDateAttribute() : base("{0} cannot be in the future or more than 60 years ago.")
    {
    }

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is not DateOnly date)
            return ValidationResult.Success; // [Required] handles "missing"

        var today = DateOnly.FromDateTime(DateTime.Now);
        if (date > today || date < today.AddYears(-MaxYearsAgo))
            return new ValidationResult(FormatErrorMessage(validationContext.DisplayName));

        return ValidationResult.Success;
    }

    public void AddValidation(ClientModelValidationContext context)
    {
        Merge(context.Attributes, "data-val", "true");
        Merge(context.Attributes, "data-val-pastdate", FormatErrorMessage(context.ModelMetadata.GetDisplayName()));
        Merge(context.Attributes, "data-val-pastdate-maxyears", MaxYearsAgo.ToString());
    }

    private static void Merge(IDictionary<string, string> attributes, string key, string value)
        => attributes.TryAdd(key, value);
}
