using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace WetClinicMVC.Validation;

/// <summary>
/// The value must be later than another property of the same model (closing time after opening time,
/// next dose after the date given). Works for DateOnly and TimeOnly, on the server and in the browser.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public class IsAfterAttribute : ValidationAttribute, IClientModelValidator
{
    public string OtherProperty { get; }

    public IsAfterAttribute(string otherProperty, string errorMessage) : base(errorMessage)
    {
        OtherProperty = otherProperty;
    }

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        var other = validationContext.ObjectType.GetProperty(OtherProperty)?.GetValue(validationContext.ObjectInstance);
        if (value is not IComparable current || other is null || other.GetType() != value.GetType())
            return ValidationResult.Success; // missing values are handled by [Required]

        return current.CompareTo(other) > 0
            ? ValidationResult.Success
            : new ValidationResult(ErrorMessage);
    }

    public void AddValidation(ClientModelValidationContext context)
    {
        context.Attributes.TryAdd("data-val", "true");
        context.Attributes.TryAdd("data-val-isafter", ErrorMessage ?? "Invalid value.");
        context.Attributes.TryAdd("data-val-isafter-other", OtherProperty);
    }
}
