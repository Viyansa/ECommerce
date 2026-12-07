using System.ComponentModel.DataAnnotations;

namespace ECommerce.Api.Services;

internal static class RequestValidator
{
    public static void Validate(object request)
    {
        var validationResults = new List<ValidationResult>();
        var isValid = Validator.TryValidateObject(
            request,
            new ValidationContext(request),
            validationResults,
            validateAllProperties: true);

        if (!isValid)
        {
            var message = string.Join(" ", validationResults.Select(result => result.ErrorMessage));
            throw new BusinessValidationException(message);
        }
    }
}
