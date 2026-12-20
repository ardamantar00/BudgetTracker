namespace BudgetTracker.Entities.Enums;

/// <summary>
/// İşlem türü (Gelir veya Gider).
/// </summary>
public enum TransactionType
{
    GELIR = 1,
    GIDER = 2
}

/// <summary>
/// Gelir ve gider kategorileri (FR-03.1).
/// </summary>
public enum Category
{
    MARKET = 1,
    ULASIM = 2,
    FATURA = 3,
    EGLENCE = 4,
    EGITIM = 5,
    BURS_MAAS = 6,
    DIGER = 7
}

/// <summary>
/// Limit aşım uyarı seviyesi (FR-07).
/// </summary>
public enum AlertLevel
{
    SARI = 1,
    KIRMIZI = 2
}

/// <summary>
/// Tasarruf hedefi durumu (FR-11).
/// </summary>
public enum GoalStatus
{
    AKTIF = 1,
    TAMAMLANDI = 2
}

/// <summary>
/// Enum değerlerini arayüzde gösterilecek Türkçe metinlere çeviren yardımcı metotlar.
/// </summary>
public static class EnumDisplayExtensions
{
    public static string ToDisplayName(this Category category) => category switch
    {
        Category.MARKET => "Market",
        Category.ULASIM => "Ulaşım",
        Category.FATURA => "Fatura",
        Category.EGLENCE => "Eğlence",
        Category.EGITIM => "Eğitim",
        Category.BURS_MAAS => "Burs/Maaş",
        Category.DIGER => "Diğer",
        _ => category.ToString()
    };

    public static string ToDisplayName(this TransactionType type) => type switch
    {
        TransactionType.GELIR => "Gelir",
        TransactionType.GIDER => "Gider",
        _ => type.ToString()
    };

    public static string ToDisplayName(this GoalStatus status) => status switch
    {
        GoalStatus.AKTIF => "Aktif",
        GoalStatus.TAMAMLANDI => "Tamamlandı",
        _ => status.ToString()
    };
}
