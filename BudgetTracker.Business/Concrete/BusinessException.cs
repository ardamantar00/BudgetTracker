using FluentValidation.Results;

namespace BudgetTracker.Business.Concrete;

/// <summary>
/// İş kuralı ve doğrulama hatalarını API katmanına taşımak için kullanılan özel istisna.
/// </summary>
public class BusinessException : Exception
{
    public int StatusCode { get; }
    public Dictionary<string, string[]> Errors { get; }

    public BusinessException(string message, int statusCode = 400, Dictionary<string, string[]>? errors = null)
        : base(message)
    {
        StatusCode = statusCode;
        Errors = errors ?? new Dictionary<string, string[]>();
    }

    public static BusinessException FromValidation(ValidationResult result)
    {
        var dict = result.Errors
            .GroupBy(e => e.PropertyName)
            .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).Distinct().ToArray());

        var firstMessage = result.Errors.FirstOrDefault()?.ErrorMessage ?? "Doğrulama hatası";
        return new BusinessException(firstMessage, 400, dict);
    }
}
