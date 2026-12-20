using System.Globalization;
using System.Text.RegularExpressions;

namespace BudgetTracker.Business.Helpers;

/// <summary>
/// Test edilebilir tarih/saat sağlayıcı sözleşmesi.
/// </summary>
public interface IDateTimeProvider
{
    DateTime UtcNow { get; }
    DateOnly Today { get; }
}

/// <summary>
/// Gerçek sistem saatini dönen varsayılan sağlayıcı.
/// </summary>
public class SystemDateTimeProvider : IDateTimeProvider
{
    public DateTime UtcNow => DateTime.UtcNow;
    public DateOnly Today => DateOnly.FromDateTime(DateTime.Now);
}

/// <summary>
/// Tutar ayrıştırma sonuç tipi.
/// </summary>
public enum MoneyParseError
{
    None,
    InvalidFormat,
    TooManyDecimals
}

/// <summary>
/// NFR-03 ve UC-15 kurallarına uygun olarak Türkçe/uluslararası tutar girişlerini
/// yuvarlama sapması olmadan kuruş (long) cinsine çeviren yardımcı sınıf.
/// </summary>
public static partial class MoneyParser
{
    public const long MinTransactionKurus = 1;                  // 0,01 TL
    public const long MaxTransactionKurus = 999_999_999;        // 9.999.999,99 TL

    private static readonly CultureInfo TrCulture = CultureInfo.GetCultureInfo("tr-TR");

    /// <summary>
    /// "450", "450,5", "1.000,01", "12.50" gibi girdileri kuruş cinsinden long değere çevirir.
    /// </summary>
    public static bool TryParseToKurus(string? rawInput, out long kurus, out MoneyParseError error)
    {
        kurus = 0;
        error = MoneyParseError.None;

        if (string.IsNullOrWhiteSpace(rawInput))
        {
            error = MoneyParseError.InvalidFormat;
            return false;
        }

        var text = rawInput.Trim().Replace(" ", "").Replace("TL", "", StringComparison.OrdinalIgnoreCase).Replace("₺", "");
        if (string.IsNullOrEmpty(text))
        {
            error = MoneyParseError.InvalidFormat;
            return false;
        }

        bool isNegative = false;
        if (text.StartsWith('-'))
        {
            isNegative = true;
            text = text[1..];
        }
        else if (text.StartsWith('+'))
        {
            text = text[1..];
        }

        if (string.IsNullOrEmpty(text))
        {
            error = MoneyParseError.InvalidFormat;
            return false;
        }

        string intPart;
        string fracPart = "";

        bool hasComma = text.Contains(',');
        bool hasDot = text.Contains('.');

        if (hasComma && hasDot)
        {
            // Türkçe format: 1.000,50 (nokta binlik, virgül ondalık)
            int lastComma = text.LastIndexOf(',');
            int lastDot = text.LastIndexOf('.');
            if (lastComma > lastDot)
            {
                intPart = text[..lastComma].Replace(".", "");
                fracPart = text[(lastComma + 1)..];
            }
            else
            {
                // 1,000.50 (virgül binlik, nokta ondalık)
                intPart = text[..lastDot].Replace(",", "");
                fracPart = text[(lastDot + 1)..];
            }
        }
        else if (hasComma)
        {
            var parts = text.Split(',');
            if (parts.Length != 2)
            {
                error = MoneyParseError.InvalidFormat;
                return false;
            }
            intPart = parts[0];
            fracPart = parts[1];
        }
        else if (hasDot)
        {
            var parts = text.Split('.');
            if (parts.Length == 2 && parts[1].Length != 3)
            {
                // "12.50" veya "12.5" veya "12.3456" -> ondalık ayırıcı
                intPart = parts[0];
                fracPart = parts[1];
            }
            else if (parts.Length >= 2 && parts.Skip(1).All(p => p.Length == 3))
            {
                // "1.000" veya "1.000.000" -> Türkçe binlik ayırıcı
                intPart = string.Concat(parts);
                fracPart = "";
            }
            else
            {
                error = MoneyParseError.InvalidFormat;
                return false;
            }
        }
        else
        {
            intPart = text;
        }

        if (string.IsNullOrEmpty(intPart))
            intPart = "0";

        if (!DigitsOnlyRegex().IsMatch(intPart) || (!string.IsNullOrEmpty(fracPart) && !DigitsOnlyRegex().IsMatch(fracPart)))
        {
            error = MoneyParseError.InvalidFormat;
            return false;
        }

        if (fracPart.Length > 2)
        {
            error = MoneyParseError.TooManyDecimals;
            return false;
        }

        if (!long.TryParse(intPart, NumberStyles.None, CultureInfo.InvariantCulture, out long whole))
        {
            error = MoneyParseError.InvalidFormat;
            return false;
        }

        long cents = 0;
        if (fracPart.Length == 1)
            cents = (fracPart[0] - '0') * 10;
        else if (fracPart.Length == 2)
            cents = long.Parse(fracPart, CultureInfo.InvariantCulture);

        try
        {
            checked
            {
                kurus = whole * 100 + cents;
                if (isNegative) kurus = -kurus;
            }
            return true;
        }
        catch (OverflowException)
        {
            error = MoneyParseError.InvalidFormat;
            return false;
        }
    }

    /// <summary>
    /// Kuruş değerini Türkçe para biçimine çevirir (ör. "12.345,60 TL").
    /// </summary>
    public static string FormatTl(long kurus) => FormatTl(kurus / 100m);

    public static string FormatTl(decimal amount) => $"{amount.ToString("N2", TrCulture)} TL";

    /// <summary>
    /// "YYYY-MM" stringini (Year, Month) ikilisine ayırır.
    /// </summary>
    public static bool TryParseYearMonth(string? month, out int year, out int monthNum)
    {
        year = 0;
        monthNum = 0;
        if (string.IsNullOrWhiteSpace(month)) return false;
        var parts = month.Split('-');
        if (parts.Length != 2) return false;
        return int.TryParse(parts[0], out year)
               && int.TryParse(parts[1], out monthNum)
               && year >= 2000 && year <= 2100
               && monthNum >= 1 && monthNum <= 12;
    }

    public static string ToYearMonth(DateOnly date) => $"{date.Year:D4}-{date.Month:D2}";

    [GeneratedRegex("^[0-9]+$")]
    private static partial Regex DigitsOnlyRegex();
}
