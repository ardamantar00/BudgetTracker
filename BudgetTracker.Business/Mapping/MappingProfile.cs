using AutoMapper;
using BudgetTracker.Entities.Concrete;
using BudgetTracker.Entities.DTOs;

namespace BudgetTracker.Business.Mapping;

/// <summary>
/// Entity <-> DTO dönüşümlerini tanımlayan AutoMapper profili.
/// PasswordHash gibi hassas alanlar hiçbir DTO'ya eşlenmez (NFR-04, FR-14.1).
/// </summary>
public class MappingProfile : Profile
{
    public MappingProfile()
    {
        CreateMap<User, UserProfileDto>();

        CreateMap<Transaction, TransactionDto>();
        CreateMap<Transaction, BackupTransactionDto>().ReverseMap();

        CreateMap<BudgetLimit, BudgetLimitDto>();
        CreateMap<BudgetLimit, BackupLimitDto>().ReverseMap();

        CreateMap<SavingsGoal, SavingsGoalDto>()
            .ForMember(dest => dest.ProgressPercentage, opt => opt.MapFrom(src => src.GetProgressPercentage()));
        CreateMap<SavingsGoal, BackupGoalDto>().ReverseMap();

        CreateMap<Badge, BadgeDto>()
            .ForMember(dest => dest.IsEarned, opt => opt.MapFrom(_ => true));
        CreateMap<Badge, BackupBadgeDto>().ReverseMap();
    }
}
