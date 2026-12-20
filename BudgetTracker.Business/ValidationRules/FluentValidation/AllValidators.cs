using System.Text.RegularExpressions;
using BudgetTracker.Business.Helpers;
using BudgetTracker.Entities.DTOs;
using FluentValidation;

namespace BudgetTracker.Business.ValidationRules.FluentValidation;

/// <summary>
/// Kayıt formu doğrulama kuralları (FR-01.1).
/// </summary>
public class RegisterDtoValidator : AbstractValidator<RegisterDto>
{
    private static readonly Regex EmailRegex = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);

    public RegisterDtoValidator()
    {
        RuleFor(x => x.Username)
            .NotEmpty().WithMessage("Kullanıcı adı zorunludur");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("E-posta zorunludur")
            .Must(email => string.IsNullOrWhiteSpace(email) || EmailRegex.IsMatch(email.Trim()))
            .WithMessage("Geçerli bir e-posta adresi girin");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Şifre zorunludur")
            .Must(p => string.IsNullOrEmpty(p) || (p.Length >= 8 && p.Any(char.IsLetter) && p.Any(char.IsDigit)))
            .WithMessage("Şifre en az 8 karakter olmalı, harf ve rakam içermelidir");
    }
}

/// <summary>
/// Giriş formu doğrulama kuralları (FR-02.2).
/// </summary>
public class LoginDtoValidator : AbstractValidator<LoginDto>
{
    public LoginDtoValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("E-posta ve şifre zorunludur");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("E-posta ve şifre zorunludur");
    }
}

/// <summary>
/// İşlem ekleme doğrulama kuralları (FR-03.1, FR-03.2, NFR-03).
/// </summary>
public class TransactionCreateDtoValidator : AbstractValidator<TransactionCreateDto>
{
    public TransactionCreateDtoValidator(IDateTimeProvider clock)
    {
        RuleFor(x => x.Type)
            .IsInEnum().WithMessage("Geçerli bir işlem türü seçin");

        RuleFor(x => x.Category)
            .NotNull().WithMessage("Kategori seçin")
            .IsInEnum().WithMessage("Kategori seçin");

        RuleFor(x => x.AmountText)
            .Custom((amountText, context) => ValidateTransactionAmount(amountText, context));

        RuleFor(x => x.Date)
            .NotNull().WithMessage("Tarih zorunludur")
            .Must(d => !d.HasValue || d.Value <= clock.Today)
            .WithMessage("Gelecek tarihli işlem eklenemez");
    }

    internal static void ValidateTransactionAmount<T>(string? amountText, ValidationContext<T> context)
    {
        if (!MoneyParser.TryParseToKurus(amountText, out long kurus, out var error))
        {
            if (error == MoneyParseError.TooManyDecimals)
                context.AddFailure("AmountText", "Tutar en fazla iki ondalık basamak içerebilir");
            else
                context.AddFailure("AmountText", "Geçerli bir tutar girin");
            return;
        }

        if (kurus < MoneyParser.MinTransactionKurus || kurus > MoneyParser.MaxTransactionKurus)
        {
            context.AddFailure("AmountText", "Tutar 0,01 ile 9.999.999,99 TL arasında olmalıdır");
        }
    }
}

/// <summary>
/// İşlem düzenleme doğrulama kuralları (FR-04.1).
/// </summary>
public class TransactionUpdateDtoValidator : AbstractValidator<TransactionUpdateDto>
{
    public TransactionUpdateDtoValidator(IDateTimeProvider clock)
    {
        RuleFor(x => x.Type)
            .IsInEnum().WithMessage("Geçerli bir işlem türü seçin");

        RuleFor(x => x.Category)
            .NotNull().WithMessage("Kategori seçin")
            .IsInEnum().WithMessage("Kategori seçin");

        RuleFor(x => x.AmountText)
            .Custom((amountText, context) => TransactionCreateDtoValidator.ValidateTransactionAmount(amountText, context));

        RuleFor(x => x.Date)
            .NotNull().WithMessage("Tarih zorunludur")
            .Must(d => !d.HasValue || d.Value <= clock.Today)
            .WithMessage("Gelecek tarihli işlem eklenemez");
    }
}

/// <summary>
/// Kategori limiti doğrulama kuralları (FR-06.1).
/// </summary>
public class LimitUpsertDtoValidator : AbstractValidator<LimitUpsertDto>
{
    public LimitUpsertDtoValidator()
    {
        RuleFor(x => x.Category)
            .IsInEnum().WithMessage("Kategori seçin");

        RuleFor(x => x.MonthlyLimitText)
            .Custom((limitText, context) =>
            {
                if (!MoneyParser.TryParseToKurus(limitText, out long kurus, out var error))
                {
                    if (error == MoneyParseError.TooManyDecimals)
                        context.AddFailure("MonthlyLimitText", "Tutar en fazla iki ondalık basamak içerebilir");
                    else
                        context.AddFailure("MonthlyLimitText", "Limit 0,01 TL veya daha büyük olmalıdır");
                    return;
                }

                if (kurus < MoneyParser.MinTransactionKurus || kurus > MoneyParser.MaxTransactionKurus)
                    context.AddFailure("MonthlyLimitText", "Limit 0,01 TL veya daha büyük olmalıdır");
            });
    }
}

/// <summary>
/// Tasarruf hedefi oluşturma kuralları (FR-10.1).
/// </summary>
public class GoalCreateDtoValidator : AbstractValidator<GoalCreateDto>
{
    public GoalCreateDtoValidator()
    {
        RuleFor(x => x.Name)
            .Must(n => !string.IsNullOrWhiteSpace(n))
            .WithMessage("Hedef adı zorunludur");

        RuleFor(x => x.TargetAmountText)
            .Custom((targetText, context) =>
            {
                if (!MoneyParser.TryParseToKurus(targetText, out long kurus, out var error))
                {
                    if (error == MoneyParseError.TooManyDecimals)
                        context.AddFailure("TargetAmountText", "Tutar en fazla iki ondalık basamak içerebilir");
                    else
                        context.AddFailure("TargetAmountText", "Hedef tutarı 0,01 TL veya daha büyük olmalıdır");
                    return;
                }

                if (kurus < MoneyParser.MinTransactionKurus || kurus > MoneyParser.MaxTransactionKurus)
                    context.AddFailure("TargetAmountText", "Hedef tutarı 0,01 TL veya daha büyük olmalıdır");
            });
    }
}

/// <summary>
/// Hedefe para ayırma doğrulama kuralları (FR-10.2).
/// </summary>
public class GoalAllocateDtoValidator : AbstractValidator<GoalAllocateDto>
{
    public GoalAllocateDtoValidator()
    {
        RuleFor(x => x.AmountText)
            .Custom((amountText, context) =>
            {
                if (!MoneyParser.TryParseToKurus(amountText, out long kurus, out var error))
                {
                    if (error == MoneyParseError.TooManyDecimals)
                        context.AddFailure("AmountText", "Tutar en fazla iki ondalık basamak içerebilir");
                    else
                        context.AddFailure("AmountText", "Geçerli bir tutar girin");
                    return;
                }

                if (kurus < MoneyParser.MinTransactionKurus)
                    context.AddFailure("AmountText", "Tutar 0,01 TL veya daha büyük olmalıdır");
            });
    }
}
