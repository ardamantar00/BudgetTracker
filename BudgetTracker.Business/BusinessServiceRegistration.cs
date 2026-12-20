using BudgetTracker.Business.Abstract;
using BudgetTracker.Business.Concrete;
using BudgetTracker.Business.Helpers;
using BudgetTracker.Business.Mapping;
using BudgetTracker.Business.Security;
using BudgetTracker.Business.ValidationRules.FluentValidation;
using BudgetTracker.DataAccess.Abstract;
using BudgetTracker.DataAccess.Concrete;
using BudgetTracker.Entities.DTOs;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace BudgetTracker.Business;

/// <summary>
/// Business, AutoMapper ve FluentValidation bağımlılıklarını DI konteynerine kaydeden eklenti sınıfı.
/// </summary>
public static class BusinessServiceRegistration
{
    public static IServiceCollection AddBudgetTrackerBusiness(this IServiceCollection services, JwtOptions jwtOptions)
    {
        services.AddSingleton(jwtOptions);
        services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();
        services.AddSingleton<IJwtTokenGenerator, JwtTokenGenerator>();

        // AutoMapper
        services.AddAutoMapper(typeof(MappingProfile).Assembly);

        // FluentValidation
        services.AddScoped<IValidator<RegisterDto>, RegisterDtoValidator>();
        services.AddScoped<IValidator<LoginDto>, LoginDtoValidator>();
        services.AddScoped<IValidator<TransactionCreateDto>, TransactionCreateDtoValidator>();
        services.AddScoped<IValidator<TransactionUpdateDto>, TransactionUpdateDtoValidator>();
        services.AddScoped<IValidator<LimitUpsertDto>, LimitUpsertDtoValidator>();
        services.AddScoped<IValidator<GoalCreateDto>, GoalCreateDtoValidator>();
        services.AddScoped<IValidator<GoalAllocateDto>, GoalAllocateDtoValidator>();

        // DataAccess
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        // Business Services
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<ITransactionManager, TransactionManager>();
        services.AddScoped<ILimitManager, LimitManager>();
        services.AddScoped<IGoalManager, GoalManager>();
        services.AddScoped<IBadgeService, BadgeService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddScoped<IBackupService, BackupService>();

        return services;
    }
}
