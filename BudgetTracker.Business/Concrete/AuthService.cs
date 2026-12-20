using AutoMapper;
using BudgetTracker.Business.Abstract;
using BudgetTracker.Business.Helpers;
using BudgetTracker.Business.Security;
using BudgetTracker.DataAccess.Abstract;
using BudgetTracker.Entities.Concrete;
using BudgetTracker.Entities.DTOs;
using FluentValidation;

namespace BudgetTracker.Business.Concrete;

/// <summary>
/// Kullanıcı kayıt, giriş, oturum ve profil işlemlerini yönetir (FR-01, FR-02).
/// </summary>
public class AuthService : IAuthService
{
    private readonly IUnitOfWork _uow;
    private readonly IMapper _mapper;
    private readonly IValidator<RegisterDto> _registerValidator;
    private readonly IValidator<LoginDto> _loginValidator;
    private readonly IJwtTokenGenerator _jwtGenerator;
    private readonly ITransactionManager _transactionManager;
    private readonly IBadgeService _badgeService;
    private readonly IDateTimeProvider _clock;

    public AuthService(
        IUnitOfWork uow,
        IMapper mapper,
        IValidator<RegisterDto> registerValidator,
        IValidator<LoginDto> loginValidator,
        IJwtTokenGenerator jwtGenerator,
        ITransactionManager transactionManager,
        IBadgeService badgeService,
        IDateTimeProvider clock)
    {
        _uow = uow;
        _mapper = mapper;
        _registerValidator = registerValidator;
        _loginValidator = loginValidator;
        _jwtGenerator = jwtGenerator;
        _transactionManager = transactionManager;
        _badgeService = badgeService;
        _clock = clock;
    }

    public async Task<UserProfileDto> RegisterAsync(RegisterDto dto)
    {
        var validation = await _registerValidator.ValidateAsync(dto);
        if (!validation.IsValid)
            throw BusinessException.FromValidation(validation);

        var normalizedEmail = dto.Email.Trim().ToLowerInvariant();

        // FR-01.2: Aynı e-posta ile ikinci kayıt engellenir
        bool emailExists = await _uow.Users.AnyAsync(u => u.Email == normalizedEmail);
        if (emailExists)
        {
            throw new BusinessException(
                "Bu e-posta adresi zaten kayıtlı",
                400,
                new Dictionary<string, string[]> { ["Email"] = new[] { "Bu e-posta adresi zaten kayıtlı" } });
        }

        var user = new User
        {
            Username = dto.Username.Trim(),
            Email = normalizedEmail,
            PasswordHash = PasswordHasher.Hash(dto.Password),
            CreatedAt = _clock.UtcNow
        };

        await _uow.Users.AddAsync(user);
        await _uow.SaveChangesAsync();

        return _mapper.Map<UserProfileDto>(user);
    }

    public async Task<AuthResponseDto> LoginAsync(LoginDto dto)
    {
        var validation = await _loginValidator.ValidateAsync(dto);
        if (!validation.IsValid)
            throw BusinessException.FromValidation(validation);

        var normalizedEmail = dto.Email.Trim().ToLowerInvariant();
        var user = await _uow.Users.FirstOrDefaultAsync(u => u.Email == normalizedEmail);

        // FR-02.2: Kayıtlı olmayan e-posta ve yanlış şifre için aynı genel hata
        if (user is null || !PasswordHasher.Verify(dto.Password, user.PasswordHash))
            throw new BusinessException("E-posta veya şifre hatalı", 401);

        // FR-13.1: Girişte tekrarlayan işlemlerin bu aya ait kopyalarını oluştur
        int recurringCount = await _transactionManager.CreateRecurringForMonthAsync(user.Id);

        // FR-12.1: Geçen ay bittiyse Disiplinli Bütçeci rozetini kontrol et
        var prevMonthDate = _clock.Today.AddMonths(-1);
        var newlyEarned = new List<BadgeDto>();
        var disciplinedBadge = await _badgeService.CheckDisciplinedBudgeterAsync(
            user.Id, MoneyParser.ToYearMonth(prevMonthDate));
        if (disciplinedBadge is not null)
            newlyEarned.Add(disciplinedBadge);

        var token = _jwtGenerator.GenerateToken(user);

        return new AuthResponseDto
        {
            Token = token,
            User = _mapper.Map<UserProfileDto>(user),
            RecurringCreatedCount = recurringCount,
            NewlyEarnedBadges = newlyEarned
        };
    }

    public async Task<ProfileOverviewDto> GetProfileOverviewAsync(string userId)
    {
        var user = await _uow.Users.GetByIdAsync(userId)
            ?? throw new BusinessException("Kullanıcı bulunamadı", 404);

        var badges = await _badgeService.GetAllBadgesWithStatusAsync(userId);

        return new ProfileOverviewDto
        {
            User = _mapper.Map<UserProfileDto>(user),
            Badges = badges,
            StreakTarget = 30
        };
    }
}
