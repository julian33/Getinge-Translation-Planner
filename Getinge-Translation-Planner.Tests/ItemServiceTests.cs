using Getinge_Translation_Planner.Data;
using Getinge_Translation_Planner.Model;
using Microsoft.EntityFrameworkCore;
using System;
using System.Globalization;
using Getinge_Translation_Planner.DataModels;
using Getinge_Translation_Planner.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

using Shouldly;
using Xunit;
using Microsoft.EntityFrameworkCore.Query;


using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore.Infrastructure;

public class ItemTestDbContextFactory : IDbContextFactory<AppDbContext>, IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly DbContextOptions<AppDbContext> _options;

    public ItemTestDbContextFactory()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();

        _options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .Options;

        using var db = CreateDbContext();
        db.Database.EnsureCreated();
    }

    public AppDbContext CreateDbContext() => new AppDbContext(_options);

    public void Dispose()
    {
        _connection.Dispose();
    }
}



public class ItemServiceTests
{
    private readonly ItemService _itemService;
    private readonly IDbContextFactory<AppDbContext> _factory;
    private readonly EmailService _emailService;
    private readonly QuotaService _quotaService;

    public ItemServiceTests()
    {
        _factory = new ItemTestDbContextFactory(); // unique DB per test instance

        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Email:Address"] = "noreply.getinge.tp@gmail.com",
                ["Email:AppPasswordKey"] = "evrn myba offx fusu",
                ["Email:DisplayName"] = "Getinge Translation Planner"
            })
            .Build();

        _emailService = new EmailService(config);
        _quotaService = new QuotaService(_factory);
        _itemService = new ItemService(_factory, _emailService, NullLogger<ItemService>.Instance, _quotaService);

    }

    [Fact]
    public async Task CreateItemAsync_Should_Succeed()
    {
        // Arrange: seed a user so the lookup succeeds
        int userId;
        using (var db = _factory.CreateDbContext())
        {
            var user = new User
            {
                Name = "Test User",
                Email = "test.user@example.com",
                CreateTime = DateTime.UtcNow
            };
            db.Users.Add(user);
            await db.SaveChangesAsync();
            userId = user.UserId;
        }

        string description = "test-description";
        string language = "test-language";
        string sourceLanguage = "default";
        int wordCount = 50;
        string version = "version-1";

        // Act
        TranslationItem item = await _itemService.CreateItemAsync(
            userId, description, language, sourceLanguage, wordCount, version);

        // Assert
        item.ShouldNotBeNull();
        item.UserId.ShouldBe(userId);
        item.ItemDescription.ShouldBe(description);
        item.Language.ShouldBe(language);
        item.SourceLanguage.ShouldBe(sourceLanguage);
        item.WordCount.ShouldBe(wordCount);
        item.Version.ShouldBe(version);
    }

    [Fact]
    public async Task CreateItemAsync_Invalid_Inputs_Should_Fail()
    {
        // Arrange: seed a user so the lookup succeeds
        int userId;
        using (var db = _factory.CreateDbContext())
        {
            var user = new User
            {
                Name = "Test User",
                Email = "test.user@example.com",
                CreateTime = DateTime.UtcNow
            };
            db.Users.Add(user);
            await db.SaveChangesAsync();
            userId = user.UserId;
        }

        string description = "test-description";
        string language = "test-language";
        string sourceLanguage = "default";
        int wordCount = 50;
        string version = "version-1";

        // Act
        var exception1 = await Assert.ThrowsAsync<ArgumentException>(() => _itemService.CreateItemAsync(
            userId, "", language, sourceLanguage, wordCount, version));

        var exception2 = await Assert.ThrowsAsync<ArgumentException>(() => _itemService.CreateItemAsync(
            userId, description, "", sourceLanguage, wordCount, version));

        var exception3 = await Assert.ThrowsAsync<ArgumentException>(() => _itemService.CreateItemAsync(
            userId, description, language, "", wordCount, version));

        var exception4 = await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => _itemService.CreateItemAsync(
            userId, description, language, sourceLanguage, 0, version));

        var exception5 = await Assert.ThrowsAsync<KeyNotFoundException>(() => _itemService.CreateItemAsync(
            999999, description, language, sourceLanguage, wordCount, version));
        
    }

    [Fact]
    public async Task DeleteItemAsync_Should_Succeed()
    {
        // Arrange: setup an item we can delete later.
        int userId;
        using (var db = _factory.CreateDbContext())
        {
            var user = new User
            {
                Name = "Test User",
                Email = "test.user@example.com",
                CreateTime = DateTime.UtcNow
            };
            db.Users.Add(user);
            await db.SaveChangesAsync();
            userId = user.UserId;
        }

        string description = "test-description";
        string language = "test-language";
        string sourceLanguage = "default";
        int wordCount = 50;
        string version = "version-1";

        TranslationItem item = await _itemService.CreateItemAsync(
            userId, description, language, sourceLanguage, wordCount, version);
        
        // Act: delete the item.
        bool result = await _itemService.DeleteItemAsync(item.ItemId);

        result.ShouldBeTrue();
    }

    [Fact]
    public async Task DeleteItemAsync_Invalid_Id_Should_Fail()
    {
        // Act: delete an invalid id
        bool result = await _itemService.DeleteItemAsync(9999);

        result.ShouldBeFalse();
    }


    [Fact]
    public async Task ConnectItemToTaskAsync_Should_Succeed()
    {
        // Arrange
        int userId;
        using (var db = _factory.CreateDbContext())
        {
            var user = new User
            {
                Name = "Test User",
                Email = "test.user@example.com",
                CreateTime = DateTime.UtcNow
            };
            db.Users.Add(user);
            await db.SaveChangesAsync();
            userId = user.UserId;
        }

        string description = "test-description";
        string language = "test-language";
        string sourceLanguage = "default";
        int wordCount = 50;
        string version = "version-1";

        TranslationItem item = await _itemService.CreateItemAsync(
            userId, description, language, sourceLanguage, wordCount, version);

        // Act
        //async Task<TranslationTask> ConnectItemToTaskAsync(int itemId, int userId, DateTime deadline, long externalFileId)
        TranslationTask result = await _itemService.ConnectItemToTaskAsync(item.ItemId, userId, DateTime.MaxValue, 999);

        result.ShouldNotBeNull();
    }

    [Fact]
    public async Task ConnectItemToTaskAsync_Invalid_Options_Should_Fail()
    {
        // Arrange
        int userId;
        using (var db = _factory.CreateDbContext())
        {
            var user = new User
            {
                Name = "Test User",
                Email = "test.user@example.com",
                CreateTime = DateTime.UtcNow
            };
            db.Users.Add(user);
            await db.SaveChangesAsync();
            userId = user.UserId;
        }

        string description = "test-description";
        string language = "test-language";
        string sourceLanguage = "default";
        int wordCount = 50;
        string version = "version-1";

        TranslationItem item = await _itemService.CreateItemAsync(
            userId, description, language, sourceLanguage, wordCount, version);

        // Act
        //async Task<TranslationTask> ConnectItemToTaskAsync(int itemId, int userId, DateTime deadline, long externalFileId)
        var exception1 = await Assert.ThrowsAsync<ArgumentException>(
            () => _itemService.ConnectItemToTaskAsync(item.ItemId, userId, DateTime.MinValue, 999));

        var exception2 = await Assert.ThrowsAsync<KeyNotFoundException>(
            () => _itemService.ConnectItemToTaskAsync(999, userId, DateTime.MaxValue, 999));

        var exception3 = await Assert.ThrowsAsync<KeyNotFoundException>(
            () => _itemService.ConnectItemToTaskAsync(item.ItemId, 999, DateTime.MaxValue, 999));

        TranslationTask result = await _itemService.ConnectItemToTaskAsync(item.ItemId, userId, DateTime.MaxValue, 999);
        var exception4 = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _itemService.ConnectItemToTaskAsync(item.ItemId, userId, DateTime.MaxValue, 999));
    }

    [Fact]
    public async Task IsQuotaMetAsync_Should_Succeed()
    {
        // Arrange
        int userId;
        using (var db = _factory.CreateDbContext())
        {
            var user = new User
            {
                Name = "Test User",
                Email = "test.user@example.com",
                CreateTime = DateTime.UtcNow
            };
            db.Users.Add(user);
            await db.SaveChangesAsync();
            userId = user.UserId;
        }

        string description = "test-description";
        string language = "test-language";
        string sourceLanguage = "default";
        int wordCount = 50;
        string version = "version-1";

        TranslationItem item = await _itemService.CreateItemAsync(
            userId, description, language, sourceLanguage, wordCount, version);

        // Act
        int quota = 100;
        bool result = await _quotaService.FitsInWeekAsync(DateTime.Today, item.WordCount, item.ItemId, userId);

        result.ShouldBeTrue();
        
    }

    [Fact]
    public async Task IsQuotaMetAsync_Exceeding_Quota_Should_Fail()
    {
        // Arrange
        int userId;
        using (var db = _factory.CreateDbContext())
        {
            var user = new User
            {
                Name = "Test User",
                Email = "test.user@example.com",
                CreateTime = DateTime.UtcNow
            };
            db.Users.Add(user);
            await db.SaveChangesAsync();
            userId = user.UserId;
        }

        string description = "test-description";
        string language = "test-language";
        string sourceLanguage = "default";
        int wordCount = 999;
        string version = "version-1";

        TranslationItem itemHuge = await _itemService.CreateItemAsync(
            userId, description, language, sourceLanguage, wordCount, version);

        TranslationItem itemBig1 = await _itemService.CreateItemAsync(
            userId, description, language, sourceLanguage, 75, version);

        TranslationItem itemBig2 = await _itemService.CreateItemAsync(
            userId, description, language, sourceLanguage, 75, version);

        // Act
        int quota = 100;
        await _quotaService.SetWeekQuotaAsync(DateOnly.FromDateTime(DateTime.Today.AddDays(1)), quota);

        bool hugeFits = await _quotaService.FitsInWeekAsync(DateTime.Today.AddDays(1).ToUniversalTime(), itemHuge.WordCount, itemHuge.ItemId, userId);

        await _itemService.ConnectItemToTaskAsync(itemBig1.ItemId, userId, DateTime.Today.AddDays(1), 999);

        bool result = await _quotaService.FitsInWeekAsync(
            DateTime.Today.AddDays(1).ToUniversalTime(), itemBig2.WordCount, itemBig2.ItemId, userId);

        hugeFits.ShouldBeFalse();
        result.ShouldBeFalse();
        
    }

    [Fact]
    public async Task SuggestNextDate_Should_Succeed()
    {
        // Arrange
        int userId;
        using (var db = _factory.CreateDbContext())
        {
            var user = new User
            {
                Name = "Test User",
                Email = "test.user@example.com",
                CreateTime = DateTime.UtcNow
            };
            db.Users.Add(user);
            await db.SaveChangesAsync();
            userId = user.UserId;
        }

        string description = "test-description";
        string language = "test-language";
        string sourceLanguage = "default";
        int wordCount = 999;
        string version = "version-1";

        TranslationItem itemBig1 = await _itemService.CreateItemAsync(
            userId, description, language, sourceLanguage, 75, version);

        TranslationItem itemBig2 = await _itemService.CreateItemAsync(
            userId, description, language, sourceLanguage, 75, version);

        await _itemService.ConnectItemToTaskAsync(itemBig1.ItemId, userId, DateTime.Today.AddDays(1), 999);
    
        // Act
        int quota = 100;
        await _quotaService.SetWeekQuotaAsync(DateOnly.FromDateTime(DateTime.Today.AddDays(1)), quota);

        DateTime suggestedDate = await _itemService.SuggestNextDate(DateTime.Today.AddDays(1), quota, itemBig2, userId);
        (suggestedDate > DateTime.Today.AddDays(1)).ShouldBeTrue();
        (await _quotaService.FitsInWeekAsync(suggestedDate, itemBig2.WordCount, itemBig2.ItemId, userId)).ShouldBeTrue();

    }

    [Fact]
    public async Task QueueTranslation_Should_Succeed()
    {
        // Arrange
        int userId;
        using (var db = _factory.CreateDbContext())
        {
            var user = new User
            {
                Name = "Test User",
                Email = "test.user@example.com",
                CreateTime = DateTime.UtcNow
            };
            db.Users.Add(user);
            await db.SaveChangesAsync();
            userId = user.UserId;
        }

        string description = "test-description";
        string language = "test-language";
        string sourceLanguage = "default";
        int wordCount = 999;
        string version = "version-1";

        TranslationItem item = await _itemService.CreateItemAsync(
            userId, description, language, sourceLanguage, 50, version);

        TranslationTask itemTask = await _itemService.ConnectItemToTaskAsync(
            item.ItemId, userId, DateTime.Today.AddDays(1), 999);

        using (var db = _factory.CreateDbContext())
        {
            itemTask.User = await db.Users.FirstAsync(u => u.UserId == userId);
            itemTask.TranslationItem = await db.TranslationItem.FirstAsync(i => i.ItemId == item.ItemId);
        }
        
        // Act
        int quota = 100;
        bool result = await _itemService.QueueTranslation(itemTask, quota);
        result.ShouldBeTrue();
    }

    //public async Task<List<TranslationTask>> GetAllTranslationItemsAsync()
    [Fact]
    public async Task GetAllTranslationItemsAsync_Should_Succeed()
    {
        // Arrange
        int userId;
        using (var db = _factory.CreateDbContext())
        {
            var user = new User
            {
                Name = "Test User",
                Email = "test.user@example.com",
                CreateTime = DateTime.UtcNow
            };
            db.Users.Add(user);
            await db.SaveChangesAsync();
            userId = user.UserId;
        }

        string description = "test-description";
        string language = "test-language";
        string sourceLanguage = "default";
        int wordCount = 999;
        string version = "version-1";

        TranslationItem item = await _itemService.CreateItemAsync(
            userId, description, language, sourceLanguage, 50, version);

        // Act
        List<TranslationItem> TSItems = await _itemService.GetAllTranslationItemsAsync();
        List<TranslationItem> TSItems_Expected = new List<TranslationItem> {item};
        TSItems.Select(i => i.ItemId).ShouldBe(TSItems_Expected.Select(i => i.ItemId));

    }

    //public async Task<List<TranslationTask>> GetAllTranslationTasksAsync()
    [Fact]
    public async Task GetAllTranslationTasksAsync_Should_Succeed()
    {
        // Arrange
        int userId;
        using (var db = _factory.CreateDbContext())
        {
            var user = new User
            {
                Name = "Test User",
                Email = "test.user@example.com",
                CreateTime = DateTime.UtcNow
            };
            db.Users.Add(user);
            await db.SaveChangesAsync();
            userId = user.UserId;
        }

        string description = "test-description";
        string language = "test-language";
        string sourceLanguage = "default";
        int wordCount = 999;
        string version = "version-1";

        TranslationItem item = await _itemService.CreateItemAsync(
            userId, description, language, sourceLanguage, 50, version);

        TranslationTask TSTask = await _itemService.ConnectItemToTaskAsync(
            item.ItemId, userId, DateTime.Today.AddDays(1), 999);

        // Act
        List<TranslationTask> TSTasks = await _itemService.GetAllTranslationTasksAsync();
        List<TranslationTask> TSTasks_Expected = new List<TranslationTask> {TSTask};
        TSTasks.Select(i => i.ItemId).ShouldBe(TSTasks_Expected.Select(i => i.ItemId));
    }

    //public async Task<List<TranslationTask>> GetAllTranslationTasksByUserId(int userId)
    [Fact]
    public async Task GetAllTranslationTasksByUserId_Should_Succeed()
    {
        // Arrange
        int userId;
        using (var db = _factory.CreateDbContext())
        {
            var user = new User
            {
                Name = "Test User",
                Email = "test.user@example.com",
                CreateTime = DateTime.UtcNow
            };
            db.Users.Add(user);
            await db.SaveChangesAsync();
            userId = user.UserId;
        }

        string description = "test-description";
        string language = "test-language";
        string sourceLanguage = "default";
        int wordCount = 999;
        string version = "version-1";

        TranslationItem item = await _itemService.CreateItemAsync(
            userId, description, language, sourceLanguage, 50, version);

        TranslationTask TSTask = await _itemService.ConnectItemToTaskAsync(
            item.ItemId, userId, DateTime.Today.AddDays(1), 999);


        // Act
        List<TranslationTask> TSTasks = await _itemService.GetAllTranslationTasksByUserId(userId);
        List<TranslationTask> TSTasks_Expected = new List<TranslationTask> {TSTask};
        TSTasks.Select(i => i.ItemId).ShouldBe(TSTasks_Expected.Select(i => i.ItemId));
    }

    //public async Task<List<TranslationTask>> GetUserSpecificTranslationTasksAsync(int userId)
    [Fact]
    public async Task GetUserSpecificTranslationTasksAsync_Should_Succeed()
    {
        // Arrange
        int userId;
        using (var db = _factory.CreateDbContext())
        {
            var user = new User
            {
                Name = "Test User",
                Email = "test.user@example.com",
                CreateTime = DateTime.UtcNow
            };
            db.Users.Add(user);
            await db.SaveChangesAsync();
            userId = user.UserId;
        }

        string description = "test-description";
        string language = "test-language";
        string sourceLanguage = "default";
        int wordCount = 999;
        string version = "version-1";

        TranslationItem item = await _itemService.CreateItemAsync(
            userId, description, language, sourceLanguage, 50, version);

        TranslationTask TSTask = await _itemService.ConnectItemToTaskAsync(
            item.ItemId, userId, DateTime.Today.AddDays(1), 999);


        // Act
        List<TranslationTask> TSTasks = await _itemService.GetUserSpecificTranslationTasksAsync(userId);
        List<TranslationTask> TSTasks_Expected = new List<TranslationTask> {TSTask};
        TSTasks.Select(i => i.ItemId).ShouldBe(TSTasks_Expected.Select(i => i.ItemId));
    }

}