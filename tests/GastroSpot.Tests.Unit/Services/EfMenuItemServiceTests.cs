using FluentAssertions;
using GastroSpot.Infrastructure.Services;
using GastroSpot.Shared.Models;
using GastroSpot.Tests.Unit.Infrastructure;
using Microsoft.Extensions.Logging.Abstractions;

namespace GastroSpot.Tests.Unit.Services;

public class EfMenuItemServiceTests : IDisposable
{
    private readonly TestDbContextFactory _factory;
    private readonly EfMenuItemService _service;

    public EfMenuItemServiceTests()
    {
        _factory = new TestDbContextFactory();
        _service = new EfMenuItemService(_factory, NullLogger<EfMenuItemService>.Instance, new TestCurrentUserContext());
    }

    public void Dispose() => _factory.Dispose();

    // ── GetAll ────────────────────────────────────────────────────────────────

    [Fact]
    public async Task GetAllAsync_ReturnsSeedMenuItems()
    {
        var result = await _service.GetAllAsync();
        result.Should().HaveCount(7);
    }

    [Fact]
    public async Task GetAllAsync_IncludesRestaurantNavigation()
    {
        var result = await _service.GetAllAsync();
        result.Should().AllSatisfy(m => m.Restaurant.Should().NotBeNull());
    }

    [Fact]
    public async Task GetAllAsync_ReturnsItemsOrderedByName()
    {
        var result = await _service.GetAllAsync();
        result.Should().BeInAscendingOrder(m => m.Name);
    }

    // ── GetByRestaurantId ─────────────────────────────────────────────────────

    [Fact]
    public async Task GetByRestaurantIdAsync_ReturnsOnlyMatchingRestaurant()
    {
        var result = await _service.GetByRestaurantIdAsync(1);

        result.Should().NotBeEmpty();
        result.Should().AllSatisfy(m => m.RestaurantId.Should().Be(1));
    }

    [Fact]
    public async Task GetByRestaurantIdAsync_ReturnsItemsOrderedByCategoryThenName()
    {
        var result = await _service.GetByRestaurantIdAsync(1);

        // Verify ordering by Category (int value) then Name.
        // Transform to a sortable string key and verify it is ascending.
        var keys = result.Select(m => $"{(int)m.Category:D5}{m.Name}").ToList();
        keys.Should().BeInAscendingOrder();
    }

    [Fact]
    public async Task GetByRestaurantIdAsync_WithNonExistentRestaurant_ReturnsEmpty()
    {
        var result = await _service.GetByRestaurantIdAsync(9999);
        result.Should().BeEmpty();
    }

    // ── GetById ───────────────────────────────────────────────────────────────

    [Fact]
    public async Task GetByIdAsync_WithValidId_ReturnsMenuItemWithRestaurant()
    {
        var result = await _service.GetByIdAsync(1);

        result.Should().NotBeNull();
        result!.Name.Should().Be("Spaghetti Carbonara");
        result.Restaurant.Should().NotBeNull();
        result.Restaurant!.Name.Should().Be("La Bella Italia");
    }

    [Fact]
    public async Task GetByIdAsync_WithInvalidId_ReturnsNull()
    {
        var result = await _service.GetByIdAsync(9999);
        result.Should().BeNull();
    }

    // ── Create ────────────────────────────────────────────────────────────────

    [Fact]
    public async Task CreateAsync_PersistsMenuItemAndAssignsId()
    {
        var newItem = new MenuItem
        {
            RestaurantId = 1,
            Name = "Test Item",
            Price = 25.00m,
            Category = MenuCategory.Main,
            IsAvailable = true
        };

        var created = await _service.CreateAsync(newItem);

        created.Id.Should().BeGreaterThan(0);
        created.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
        created.CreatedByUserId.Should().Be("test-user");

        var all = await _service.GetByRestaurantIdAsync(1);
        all.Should().Contain(m => m.Name == "Test Item");
    }

    // ── Update ────────────────────────────────────────────────────────────────

    [Fact]
    public async Task UpdateAsync_ChangesPersistedValues()
    {
        var item = await _service.GetByIdAsync(1);
        item!.Name = "Spaghetti Carbonara Updated";
        item.Price = 35.00m;

        var updated = await _service.UpdateAsync(item);

        updated.Name.Should().Be("Spaghetti Carbonara Updated");
        updated.Price.Should().Be(35.00m);
        updated.UpdatedAt.Should().NotBeNull();
        updated.UpdatedByUserId.Should().Be("test-user");

        var reloaded = await _service.GetByIdAsync(1);
        reloaded!.Name.Should().Be("Spaghetti Carbonara Updated");
    }

    // ── Delete ────────────────────────────────────────────────────────────────

    [Fact]
    public async Task DeleteAsync_RemovesItemFromDb()
    {
        // Create a new item with no order references, then delete it
        var newItem = new MenuItem
        {
            RestaurantId = 1, Name = "Deletable Item", Price = 10m, Category = MenuCategory.Side
        };
        var created = await _service.CreateAsync(newItem);
        var countBefore = (await _service.GetAllAsync()).Count;

        await _service.DeleteAsync(created.Id);

        var result = await _service.GetByIdAsync(created.Id);
        result.Should().BeNull();
        (await _service.GetAllAsync()).Should().HaveCount(countBefore - 1);
    }

    [Fact]
    public async Task DeleteAsync_WithNonExistentId_DoesNotThrow()
    {
        var act = async () => await _service.DeleteAsync(9999);
        await act.Should().NotThrowAsync();
    }

    // ── Search ────────────────────────────────────────────────────────────────

    [Theory]
    [InlineData(1, "carbonara", 1)]
    [InlineData(1, "PIZZA", 1)]     // case-insensitive
    [InlineData(2, "salmon", 1)]
    [InlineData(1, "notfound_xyz", 0)]
    public async Task SearchAsync_ReturnsMatchingItemsForRestaurant(int restaurantId, string term, int expectedMin)
    {
        var result = await _service.SearchAsync(restaurantId, term);
        result.Should().HaveCountGreaterThanOrEqualTo(expectedMin);
        // Only assert restaurant scoping when results exist
        if (result.Count > 0)
            result.Should().AllSatisfy(m => m.RestaurantId.Should().Be(restaurantId));
    }
}
