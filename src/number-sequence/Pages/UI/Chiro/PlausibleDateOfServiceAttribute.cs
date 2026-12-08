using number_sequence.Utilities;
using System.ComponentModel.DataAnnotations;

namespace number_sequence.Pages.UI.Chiro
{
    /// <summary>
    /// Rejects a date of service more than two years old or more than a day ahead, both against today in the viewer's zone.
    /// A parse without a date leaves <c>0001-01-01</c> since DateOnly is never null.
    /// </summary>
    [AttributeUsage(AttributeTargets.Property)]
    public sealed class PlausibleDateOfServiceAttribute : ValidationAttribute
    {
        protected override ValidationResult IsValid(object value, ValidationContext validationContext)
        {
            if (value is not DateOnly date)
            {
                return ValidationResult.Success;
            }

            // An attribute has no constructor injection, so the request comes from the validation context's services.
            HttpRequest request = (validationContext.GetService(typeof(IHttpContextAccessor)) as IHttpContextAccessor)?.HttpContext?.Request;
            DateOnly today = request is null ? DateOnly.FromDateTime(DateTime.UtcNow) : TimeZones.Today(request);
            if (date < today.AddYears(-2) || date > today.AddDays(1))
            {
                return new ValidationResult($"Date of service {date:yyyy-MM-dd} must be within the last two years and not in the future.", [validationContext.MemberName]);
            }

            return ValidationResult.Success;
        }
    }
}
