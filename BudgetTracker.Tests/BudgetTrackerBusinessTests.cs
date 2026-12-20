using AutoMapper;
using BudgetTracker.Business.Concrete;
using BudgetTracker.Business.Helpers;
using BudgetTracker.Business.Mapping;
using BudgetTracker.Business.Security;
using BudgetTracker.Business.ValidationRules.FluentValidation;
using BudgetTracker.DataAccess.Concrete;
using BudgetTracker.DataAccess.Context;
using BudgetTracker.Entities.DTOs;
using BudgetTracker.Entities.Enums;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace BudgetTracker.Tests;

internal sealed class FakeDateTimeProvider : IDateTimeProvider
{
    public DateTime UtcNow { get; set; } = new DateTime(2026, 11, 15, 10, 0, 0, DateTimeKind.Utc);
    public DateOnly Today { get; set; } = new DateOnly(2026, 11, 15);
}

internal sealed class TestFixture : IDisposable
{
    public SqliteConnection Connection { get; }
    public BudgetTrackerDbContext Db { get; }
    public FakeDateTimeProvider Clock { get; }
    public AuthService Auth { get; }
    public TransactionManager Transactions { get; }
    public LimitManager Limits { get; }
    public GoalManager Goals { get; }
    public BadgeService Badges { get; }
    public ReportService Reports { get; }
    public BackupService Backup { get; }

    public TestFixture()
    {
        Connection = new SqliteConnection("DataSource=:memory:");
        Connection.Open();

        var options = new DbContextOptionsBuilder<BudgetTrackerDbContext>()
            .UseSqlite(Connection)
            .Options;

        Db = new BudgetTrackerDbContext(options);
        Db.Database.EnsureCreated();

        Clock = new FakeDateTimeProvider();
        var mapperConfig = new MapperConfiguration(cfg => cfg.AddProfile<MappingProfile>());
        var mapper = mapperConfig.CreateMapper();
        var uow = new UnitOfWork(Db);

        Badges = new BadgeService(uow, mapper, Clock);
        Limits = new LimitManager(uow, mapper, new LimitUpsertDtoValidator());
        Reports = new ReportService(uow, Limits, mapper, Clock);
        Transactions = new TransactionManager(
            uow, mapper,
            new TransactionCreateDtoValidator(Clock),
            new TransactionUpdateDtoValidator(Clock),
            Limits, Badges, Reports, Clock);
        Goals = new GoalManager(
            uow, mapper,
            new GoalCreateDtoValidator(),
            new GoalAllocateDtoValidator(),
            Reports, Badges, Clock);
        Backup = new BackupService(uow, mapper, Clock);
        Auth = new AuthService(
            uow, mapper,
            new RegisterDtoValidator(),
            new LoginDtoValidator(),
            new JwtTokenGenerator(new JwtOptions()),
            Transactions, Badges, Clock);
    }

    public void Dispose()
    {
        Db.Dispose();
        Connection.Dispose();
    }
}

public class BudgetTrackerBusinessTests
{
    [Fact]
    public async Task Auth_PasswordBoundary_DuplicateEmail_And_Sha256Hash()
    {
        using var fx = new TestFixture();

        // Test 2: 7 karakter reddedilir
        var ex7 = await Assert.ThrowsAsync<BusinessException>(() =>
            fx.Auth.RegisterAsync(new RegisterDto { Username = "ali", Email = "ali@ornek.com", Password = "abc1234" }));
        Assert.Contains("8 karakter", ex7.Message);

        // Test 3: sadece harf / sadece rakam reddedilir
        await Assert.ThrowsAsync<BusinessException>(() =>
            fx.Auth.RegisterAsync(new RegisterDto { Username = "ali", Email = "ali@ornek.com", Password = "abcdefgh" }));
        await Assert.ThrowsAsync<BusinessException>(() =>
            fx.Auth.RegisterAsync(new RegisterDto { Username = "ali", Email = "ali@ornek.com", Password = "12345678" }));

        // Test 1 & 7: geçerli kayıt + SHA-256 hash kontrolü
        var user = await fx.Auth.RegisterAsync(new RegisterDto
        {
            Username = "salihdemir",
            Email = "salih@ornek.com",
            Password = "butce2026"
        });
        var dbUser = await fx.Db.Users.FindAsync(user.Id);
        Assert.NotNull(dbUser);
        Assert.Equal(64, dbUser!.PasswordHash.Length);
        Assert.DoesNotContain("butce2026", dbUser.PasswordHash);

        // Test 4: aynı e-posta (büyük harfli) engellenir
        var dup = await Assert.ThrowsAsync<BusinessException>(() =>
            fx.Auth.RegisterAsync(new RegisterDto { Username = "salih2", Email = "SALIH@ornek.com", Password = "yenisifre1" }));
        Assert.Equal("Bu e-posta adresi zaten kayıtlı", dup.Message);

        // Test 9 & 10: yanlış şifre ve kayıtsız e-posta aynı mesajı döner
        var wrongPwd = await Assert.ThrowsAsync<BusinessException>(() =>
            fx.Auth.LoginAsync(new LoginDto { Email = "salih@ornek.com", Password = "yanlis1234" }));
        var noUser = await Assert.ThrowsAsync<BusinessException>(() =>
            fx.Auth.LoginAsync(new LoginDto { Email = "yok@ornek.com", Password = "butce2026" }));
        Assert.Equal("E-posta veya şifre hatalı", wrongPwd.Message);
        Assert.Equal(wrongPwd.Message, noUser.Message);
    }

    [Fact]
    public void MoneyParser_TurkishFormats_And_KurusPrecision()
    {
        // Test 50: Türkçe ve noktalı yazım
        Assert.True(MoneyParser.TryParseToKurus("450", out long k1, out _));
        Assert.Equal(45000, k1);

        Assert.True(MoneyParser.TryParseToKurus("450,5", out long k2, out _));
        Assert.Equal(45050, k2);

        Assert.True(MoneyParser.TryParseToKurus("1.000,01", out long k3, out _));
        Assert.Equal(100001, k3);

        Assert.True(MoneyParser.TryParseToKurus("12.50", out long k4, out _));
        Assert.Equal(1250, k4);

        // Test 17: 3 ondalık reddedilir
        Assert.False(MoneyParser.TryParseToKurus("12,345", out _, out var err));
        Assert.Equal(MoneyParseError.TooManyDecimals, err);
    }

    [Fact]
    public async Task Transactions_Bounds_FutureDate_And_ZeroRoundingDrift()
    {
        using var fx = new TestFixture();
        var user = await fx.Auth.RegisterAsync(new RegisterDto { Username = "salih", Email = "s@ornek.com", Password = "butce2026" });

        // Test 15 & 16: 0,00 ve 10.000.000,00 reddedilir; 0,01 ve 9.999.999,99 kabul edilir
        await Assert.ThrowsAsync<BusinessException>(() => fx.Transactions.AddTransactionAsync(user.Id, new TransactionCreateDto
        { Type = TransactionType.GIDER, AmountText = "0,00", Category = Category.MARKET, Date = fx.Clock.Today }));

        await Assert.ThrowsAsync<BusinessException>(() => fx.Transactions.AddTransactionAsync(user.Id, new TransactionCreateDto
        { Type = TransactionType.GELIR, AmountText = "10.000.000,00", Category = Category.BURS_MAAS, Date = fx.Clock.Today }));

        // Test 18: Gelecek tarih reddedilir
        var futEx = await Assert.ThrowsAsync<BusinessException>(() => fx.Transactions.AddTransactionAsync(user.Id, new TransactionCreateDto
        { Type = TransactionType.GIDER, AmountText = "50", Category = Category.MARKET, Date = fx.Clock.Today.AddDays(1) }));
        Assert.Equal("Gelecek tarihli işlem eklenemez", futEx.Message);

        // Test 52: 1000 * 0,01 - 0,10 - 0,20 = tam 9,70 TL
        for (int i = 0; i < 100; i++)
        {
            await fx.Transactions.AddTransactionAsync(user.Id, new TransactionCreateDto
            { Type = TransactionType.GELIR, AmountText = "0,10", Category = Category.BURS_MAAS, Date = fx.Clock.Today });
        }
        await fx.Transactions.AddTransactionAsync(user.Id, new TransactionCreateDto
        { Type = TransactionType.GIDER, AmountText = "0,10", Category = Category.MARKET, Date = fx.Clock.Today });
        await fx.Transactions.AddTransactionAsync(user.Id, new TransactionCreateDto
        { Type = TransactionType.GIDER, AmountText = "0,20", Category = Category.MARKET, Date = fx.Clock.Today });

        var bal = await fx.Reports.GetAvailableBalanceAsync(user.Id);
        Assert.Equal(9.70m, bal);
    }

    [Fact]
    public async Task Limits_Thresholds_Yellow80_Yellow100_RedOver100()
    {
        using var fx = new TestFixture();
        var user = await fx.Auth.RegisterAsync(new RegisterDto { Username = "salih", Email = "l@ornek.com", Password = "butce2026" });

        await fx.Limits.SetLimitAsync(user.Id, new LimitUpsertDto { Category = Category.MARKET, MonthlyLimitText = "1.000,00" });

        // Test 53: 799,99 -> uyarı yok
        var tx1 = await fx.Transactions.AddTransactionAsync(user.Id, new TransactionCreateDto
        { Type = TransactionType.GIDER, AmountText = "799,99", Category = Category.MARKET, Date = new DateOnly(2026, 11, 1) });
        Assert.Empty(tx1.Alerts);

        // Test 54: +0,01 = 800,00 -> sarı (%80)
        var tx2 = await fx.Transactions.AddTransactionAsync(user.Id, new TransactionCreateDto
        { Type = TransactionType.GIDER, AmountText = "0,01", Category = Category.MARKET, Date = new DateOnly(2026, 11, 2) });
        Assert.Single(tx2.Alerts);
        Assert.Equal(AlertLevel.SARI, tx2.Alerts[0].Level);
        Assert.Equal(80m, tx2.Alerts[0].Ratio);

        // Test 55: +200,00 = 1.000,00 -> hala sarı (%100)
        var tx3 = await fx.Transactions.AddTransactionAsync(user.Id, new TransactionCreateDto
        { Type = TransactionType.GIDER, AmountText = "200,00", Category = Category.MARKET, Date = new DateOnly(2026, 11, 3) });
        Assert.Equal(AlertLevel.SARI, tx3.Alerts[0].Level);

        // Test 56: +0,01 = 1.000,01 -> kırmızı ("Market limiti 0,01 TL aşıldı")
        var tx4 = await fx.Transactions.AddTransactionAsync(user.Id, new TransactionCreateDto
        { Type = TransactionType.GIDER, AmountText = "0,01", Category = Category.MARKET, Date = new DateOnly(2026, 11, 4) });
        Assert.Equal(AlertLevel.KIRMIZI, tx4.Alerts[0].Level);
        Assert.Equal("Market limiti 0,01 TL aşıldı", tx4.Alerts[0].Message);
    }

    [Fact]
    public async Task Reports_DistributionSum100_And_DailySpendSuggestion()
    {
        using var fx = new TestFixture();
        var user = await fx.Auth.RegisterAsync(new RegisterDto { Username = "salih", Email = "r@ornek.com", Password = "butce2026" });

        // Test 34: 3 eşit 100 TL gider -> 33,34 + 33,33 + 33,33 = 100,00
        await fx.Transactions.AddTransactionAsync(user.Id, new TransactionCreateDto
        { Type = TransactionType.GIDER, AmountText = "100", Category = Category.MARKET, Date = new DateOnly(2026, 11, 5) });
        await fx.Transactions.AddTransactionAsync(user.Id, new TransactionCreateDto
        { Type = TransactionType.GIDER, AmountText = "100", Category = Category.ULASIM, Date = new DateOnly(2026, 11, 5) });
        await fx.Transactions.AddTransactionAsync(user.Id, new TransactionCreateDto
        { Type = TransactionType.GIDER, AmountText = "100", Category = Category.EGLENCE, Date = new DateOnly(2026, 11, 5) });

        var dist = await fx.Reports.GetCategoryDistributionAsync(user.Id, "2026-11");
        Assert.Equal(3, dist.Count);
        Assert.Equal(100.00m, dist.Sum(d => d.Percentage));
        Assert.Equal(33.34m, dist[0].Percentage);

        // Test 65: 15 Kasım'da kalan 3.629,60 TL / 16 gün = 226,85 TL
        await fx.Transactions.AddTransactionAsync(user.Id, new TransactionCreateDto
        { Type = TransactionType.GELIR, AmountText = "3.929,60", Category = Category.BURS_MAAS, Date = new DateOnly(2026, 11, 1) });

        var daily = await fx.Reports.GetDailySpendSuggestionAsync(user.Id, "2026-11");
        Assert.True(daily.Show);
        Assert.False(daily.IsOverBudget);
        Assert.Equal(226.85m, daily.DailyLimit);

        // Test 67: geçmiş ayda gösterilmez
        var pastDaily = await fx.Reports.GetDailySpendSuggestionAsync(user.Id, "2026-10");
        Assert.False(pastDaily.Show);
    }

    [Fact]
    public async Task Goals_FloorProgress_Completion_And_GoalHunterBadgeOnce()
    {
        using var fx = new TestFixture();
        var user = await fx.Auth.RegisterAsync(new RegisterDto { Username = "salih", Email = "g@ornek.com", Password = "butce2026" });

        await fx.Transactions.AddTransactionAsync(user.Id, new TransactionCreateDto
        { Type = TransactionType.GELIR, AmountText = "30.000,00", Category = Category.BURS_MAAS, Date = new DateOnly(2026, 11, 1) });

        var laptop = await fx.Goals.CreateGoalAsync(user.Id, new GoalCreateDto { Name = "Laptop", TargetAmountText = "25.000,00" });

        // Test 38: aynı isimde aktif hedef engeli
        var dupEx = await Assert.ThrowsAsync<BusinessException>(() =>
            fx.Goals.CreateGoalAsync(user.Id, new GoalCreateDto { Name = "laptop", TargetAmountText = "5.000" }));
        Assert.Equal("Bu isimde aktif bir hedef zaten var", dupEx.Message);

        // Test 42: 24.999,99 -> %99; +0,01 -> %100 & Tamamlandı & Hedef Avcısı rozeti
        var step1 = await fx.Goals.AllocateAsync(user.Id, laptop.Id, new GoalAllocateDto { AmountText = "24.999,99" });
        Assert.Equal(99, step1.Goal.ProgressPercentage);
        Assert.Equal(GoalStatus.AKTIF, step1.Goal.Status);

        var step2 = await fx.Goals.AllocateAsync(user.Id, laptop.Id, new GoalAllocateDto { AmountText = "0,01" });
        Assert.Equal(100, step2.Goal.ProgressPercentage);
        Assert.Equal(GoalStatus.TAMAMLANDI, step2.Goal.Status);
        Assert.Single(step2.NewlyEarnedBadges);
        Assert.Equal("Hedef Avcısı", step2.NewlyEarnedBadges[0].Name);

        // Tamamlanan hedefe para ayrılamaz
        await Assert.ThrowsAsync<BusinessException>(() =>
            fx.Goals.AllocateAsync(user.Id, laptop.Id, new GoalAllocateDto { AmountText = "0,01" }));

        // Test 60: İkinci hedefte rozet tekrar verilmez
        var tatil = await fx.Goals.CreateGoalAsync(user.Id, new GoalCreateDto { Name = "Tatil", TargetAmountText = "1.000" });
        var step3 = await fx.Goals.AllocateAsync(user.Id, tatil.Id, new GoalAllocateDto { AmountText = "1.000" });
        Assert.Empty(step3.NewlyEarnedBadges);
    }

    [Fact]
    public async Task RecurringTransactions_MonthEndClamp_And_BackupRoundtrip()
    {
        using var fx = new TestFixture();
        fx.Clock.Today = new DateOnly(2026, 11, 30);
        var user = await fx.Auth.RegisterAsync(new RegisterDto { Username = "salih", Email = "rec@ornek.com", Password = "butce2026" });

        // Test 45: 31.10.2026 tekrarlayan fatura -> Kasım 30 gün olduğu için 30.11.2026'da oluşur
        await fx.Transactions.AddTransactionAsync(user.Id, new TransactionCreateDto
        { Type = TransactionType.GIDER, AmountText = "750,00", Category = Category.FATURA, Date = new DateOnly(2026, 10, 31), IsRecurring = true });

        int firstRun = await fx.Transactions.CreateRecurringForMonthAsync(user.Id);
        int secondRun = await fx.Transactions.CreateRecurringForMonthAsync(user.Id);
        Assert.Equal(1, firstRun);
        Assert.Equal(0, secondRun);

        var allTxs = await fx.Transactions.ListTransactionsAsync(user.Id);
        Assert.Contains(allTxs, t => t.Date == new DateOnly(2026, 11, 30) && t.Amount == 750m);

        // Test 47, 48, 49: Yedek dışa aktarma (şifre yok), bozuk dosya reddi ve geri yükleme
        string json = await fx.Backup.ExportJsonAsync(user.Id);
        Assert.DoesNotContain("PasswordHash", json, StringComparison.OrdinalIgnoreCase);

        var corruptEx = await Assert.ThrowsAsync<BusinessException>(() => fx.Backup.ImportJsonAsync(user.Id, "{bozuk"));
        Assert.Equal("Yedek dosyası okunamadı", corruptEx.Message);
        Assert.Equal(2, (await fx.Transactions.ListTransactionsAsync(user.Id)).Count);

        await fx.Transactions.DeleteTransactionAsync(user.Id, allTxs[0].Id);
        Assert.Single(await fx.Transactions.ListTransactionsAsync(user.Id));

        await fx.Backup.ImportJsonAsync(user.Id, json);
        Assert.Equal(2, (await fx.Transactions.ListTransactionsAsync(user.Id)).Count);
    }

    [Fact]
    public async Task Badges_RegularRecorderStreak_And_DisciplinedBudgeter()
    {
        using var fx = new TestFixture();
        fx.Clock.Today = new DateOnly(2026, 12, 1);
        var user = await fx.Auth.RegisterAsync(new RegisterDto { Username = "salih", Email = "b@ornek.com", Password = "butce2026" });

        // Test 61: 29 gün seri -> rozet yok; 30. gün -> Düzenli Kayıtçı
        var startDay = new DateOnly(2026, 10, 16);
        for (int i = 0; i < 29; i++)
        {
            var res = await fx.Transactions.AddTransactionAsync(user.Id, new TransactionCreateDto
            { Type = TransactionType.GELIR, AmountText = "10", Category = Category.DIGER, Date = startDay.AddDays(i) });
            Assert.Empty(res.NewlyEarnedBadges);
        }
        var day30 = await fx.Transactions.AddTransactionAsync(user.Id, new TransactionCreateDto
        { Type = TransactionType.GELIR, AmountText = "10", Category = Category.DIGER, Date = startDay.AddDays(29) });
        Assert.Single(day30.NewlyEarnedBadges);
        Assert.Equal("Düzenli Kayıtçı", day30.NewlyEarnedBadges[0].Name);

        // Test 63: Disiplinli Bütçeci — Kasım limiti tam 1.000,00 TL eşit -> rozet verilir
        await fx.Limits.SetLimitAsync(user.Id, new LimitUpsertDto { Category = Category.MARKET, MonthlyLimitText = "1.000,00" });
        await fx.Transactions.AddTransactionAsync(user.Id, new TransactionCreateDto
        { Type = TransactionType.GIDER, AmountText = "1.000,00", Category = Category.MARKET, Date = new DateOnly(2026, 11, 10) });

        var discBadge = await fx.Badges.CheckDisciplinedBudgeterAsync(user.Id, "2026-11");
        Assert.NotNull(discBadge);
        Assert.Equal("Disiplinli Bütçeci", discBadge!.Name);
    }
}
