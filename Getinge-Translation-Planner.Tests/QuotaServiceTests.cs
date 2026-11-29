using Shouldly;
using Xunit;
using Getinge_Translation_Planner.Services;
using Getinge_Translation_Planner.Data; // ny
using Microsoft.EntityFrameworkCore;
using Getinge_Translation_Planner.Model; // ny

public class QuotaServiceTests
{
    private readonly IDbContextFactory<AppDbContext> _factory; // ny
    QuotaService _systemTest;

    [Fact]
    public void WeekStartOf_Wednesday_ReturnsCorrectWeekStart()
    {
        // Arrange
        var date = new DateOnly(2026, 11, 25);
        // Act
        var newDate = QuotaService.WeekStartOf(date);
        // Assert
        newDate.ShouldBe(new DateOnly(2026, 11, 23));
    }

    [Fact]
    public void WeekStartOf_Sunday_ReturnsMondayOfSameWeek()
    {
        // Arrange
        var date = new DateOnly(2026, 11, 29);
        // Act
        var newDate = QuotaService.WeekStartOf(date);
        // Assert
        newDate.ShouldBe(new DateOnly(2026, 11, 23));
    }

    [Fact]
    public void WeekStartOf_Monday_ReturnsSameDay()
    {
        // Arrange
        var date = new DateOnly(2026, 11, 23);
        // Act
        var newDate = QuotaService.WeekStartOf(date);
        // Assert
        newDate.ShouldBe(new DateOnly(2026, 11, 23));
    }

    [Fact]
    public void WeekStartOf_FirstOfJanuary_ReturnsMondayInPreviousYear()
    {
        // Arrange
        var date = new DateOnly(2027, 1, 1);
        // Act
        var newDate = QuotaService.WeekStartOf(date);
        // Assert
        newDate.ShouldBe(new DateOnly(2026, 12, 28));
    }

    // nyt
    public QuotaServiceTests()
    {
        var connectionString = "Host=localhost;Port=5432;Database=GetingeTranslationPlannerTest;Username=tp;Password=dev";
        

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        //_quotaService = new NpgsqlConnection(connectionString);

        using (var context = new AppDbContext(options))
        {
            context.Database.EnsureDeleted();
            context.Database.EnsureCreated();
        }

        _factory = new TestDbContextFactory(options);
        _systemTest = new QuotaService(_factory);
    }

    private int AddTaskToDatabase(DateTime deadlineUtc, int wordCount)
    {
        using var db = _factory.CreateDbContext();

        TranslationItem item = new TranslationItem{
            UserId = 1,
            WordCount = wordCount,
            ItemDescription = "test",
            Language = "eng",
            SourceLanguage = "dk",
            Version = "1"
            
        };
        db.TranslationItem.Add(item);
        db.SaveChanges();

        TranslationTask task = new TranslationTask
        {
            ItemId = item.ItemId,
            UserId = item.UserId,
            Deadline = deadlineUtc,
            PostTime = DateTime.UtcNow,
        };
        db.TranslationTask.Add(task);
        db.SaveChanges();

        return item.ItemId;
    }

    private void AddWeeklyQuotaToDatabase(DateOnly weekStart, int maxWords)
    {
        using var db = _factory.CreateDbContext();

        WeeklyQuota quota = new WeeklyQuota
        {
            WeekStart = weekStart,
            MaxWords = maxWords,
        };
        db.WeeklyQuotas.Add(quota);
        db.SaveChanges();
    }
    
    [Fact]
    public async Task FreeWeekGivesStandardQuota()
    {
        var WeekStarts = new DateOnly(2026, 11, 25);

        var summary = await _systemTest.GetWeekSummaryAsync(WeekStarts);

        summary.MaxWords.ShouldBe(10000);
        summary.Workload.ShouldBe(0);
        summary.isCustomQuota.ShouldBeFalse();
    }

    [Fact]
    public async Task GetWeekSummaryAsync_CustomQuotaSet_ReturnsCustomQuota()
    {
        var weekStart = new DateOnly(2026, 11, 23);
        var customQuota = 5000;

        AddWeeklyQuotaToDatabase(weekStart, customQuota);
        var summary = await _systemTest.GetWeekSummaryAsync(new DateOnly(2026, 11, 25));
        
        summary.MaxWords.ShouldBe(customQuota);
        summary.Workload.ShouldBe(0);
        summary.isCustomQuota.ShouldBeTrue();
    }

    [Fact]
    public async Task GetWeekSummaryAsync_TaskInWeek_ReturnsWorkload()
    {
        var weekStart = new DateOnly(2026, 11, 23);
        var weekMid = new DateTime(2026, 11, 25, 12, 0, 0, DateTimeKind.Utc);
        var wordCount = 1200;
        var customQuota = 5000;

        AddTaskToDatabase(weekMid, wordCount);
        AddWeeklyQuotaToDatabase(weekStart, customQuota);
        var summary = await _systemTest.GetWeekSummaryAsync(new DateOnly(2026, 11, 27));

        summary.Workload.ShouldBe(wordCount);
        summary.Remaining.ShouldBe(customQuota - wordCount);
        
    }

    [Fact]
    public async Task SetWeekQuotaAsync_NoExistingQuota_CreatesCustomQuota()
    {
        var weekStart = new DateOnly(2026, 11, 23);
        var customQuota = 7000;

        var summary = await _systemTest.SetWeekQuotaAsync(weekStart, customQuota);

        summary.MaxWords.ShouldBe(customQuota);
        summary.isCustomQuota.ShouldBeTrue();
    }

    [Fact]
    public async Task SetWeekQuotaAsync_ExistingQuota_UpdatesQuota()
    {
        var weekStart = new DateOnly(2026, 11, 23);
        var customQuota = 7000;
        var newQuota = 5000;

        AddWeeklyQuotaToDatabase(weekStart, customQuota);

        var summary = await _systemTest.SetWeekQuotaAsync(weekStart, newQuota);

        summary.MaxWords.ShouldBe(newQuota);
        summary.isCustomQuota.ShouldBeTrue();
    }

    [Fact]
    public async Task SetWeekQuotaAsync_QuotaOutOfRange_ThrowsException()
    {
        var weekStart = new DateOnly(2026, 11, 23);
        var newQuota = -1;

        var ex = await Should.ThrowAsync<ArgumentOutOfRangeException>(async () =>
        {
            await _systemTest.SetWeekQuotaAsync(weekStart, newQuota);
        });

        ex.ParamName.ShouldBe("maxWords");
    }

    [Fact]
    public async Task FitsInWeekAsync_ExactQuota_ReturnsTrue()
    {
        var weekStart = new DateOnly(2026, 11, 23);
        var weekMid = new DateTime(2026, 11, 25,  12, 0, 0, DateTimeKind.Utc);
        var customQuota = 8000;
        var wordCount = 1200;

        AddTaskToDatabase(weekMid, wordCount);
        AddWeeklyQuotaToDatabase(weekStart, customQuota);

        var fits = await _systemTest.FitsInWeekAsync(weekMid, customQuota - wordCount, 0, 0);

        fits.ShouldBeTrue();
    }

    [Fact]
    public async Task FitsInWeekAsync_OneWordPastQuota_ReturnsFalse()
    {
        var weekStart = new DateOnly(2026, 11, 23);
        var weekMid = new DateTime(2026, 11, 25,  12, 0, 0, DateTimeKind.Utc);
        var customQuota = 8000;
        var wordCount = 1200;

        AddTaskToDatabase(weekMid, wordCount);
        AddWeeklyQuotaToDatabase(weekStart, customQuota);

        var fits = await _systemTest.FitsInWeekAsync(weekMid, customQuota - wordCount + 1, 0, 0);

        fits.ShouldBeFalse();
    }

    [Fact]
    public async Task FitsInWeekAsync_MovedTaskIsNotCountedTwice_ReturnsTrue()
    {
        var weekStart = new DateOnly(2026, 11, 23);
        var weekMid = new DateTime(2026, 11, 25,  12, 0, 0, DateTimeKind.Utc);
        var customQuota = 8000;
        var wordCount = 1200;
        
        var itemId = AddTaskToDatabase(weekMid, wordCount);

        AddWeeklyQuotaToDatabase(weekStart, customQuota);

        var fits = await _systemTest.FitsInWeekAsync(weekMid, customQuota, itemId, 1);

        fits.ShouldBeTrue();
    }

    [Fact]
    public async Task GetWeekSummaryAsync_DeadlineAfterMidnightDKTime_CountsInNextWeek()
    {
        var deadline = new DateTime(2026, 11, 29, 23, 30, 0, DateTimeKind.Utc);
        AddTaskToDatabase(deadline, 1200);

        var oldWeek = await _systemTest.GetWeekSummaryAsync(new DateOnly(2026, 11, 23));
        var newWeek = await _systemTest.GetWeekSummaryAsync(new DateOnly(2026, 11, 30));

        oldWeek.Workload.ShouldBe(0);
        newWeek.Workload.ShouldBe(1200);
    }
}

// Opretter en test-database som kan kaldes til tests
public class TestDbContextFactory : IDbContextFactory<AppDbContext>
{
    private readonly DbContextOptions<AppDbContext> _options;

    public TestDbContextFactory(DbContextOptions<AppDbContext> options)
    {
        _options = options;
    } 

    public AppDbContext CreateDbContext()
    {
        return new AppDbContext(_options);
    }
}