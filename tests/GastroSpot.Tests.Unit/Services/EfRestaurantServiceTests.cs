using FluentAssertions;
using GastroSpot.Infrastructure.Services;
using GastroSpot.Shared.Models;
using GastroSpot.Tests.Unit.Infrastructure;
using Microsoft.Extensions.Logging.Abstractions;

namespace GastroSpot.Tests.Unit.Services;

public class EfRestaurantServiceTests : IDisposable
{
    private readonly TestDbContextFactory _factory;
    private readonly EfRestaurantService _service;

    public EfRestaurantServiceTests()
    {
        _factory = new TestDbContextFactory();
        _service = new EfRestaurantService(_factory, NullLogger<EfRestaurantService>.Instance, new TestCurrentUserContext());
    }

    public void Dispose() => _factory.Dispose();

    // ── GetAll ────────────────────────────────────────────────────────────────

    [Fact]
    public async Task GetAllAsync_ReturnsSeedRestaurants()
    {
        var result = await _service.GetAllAsync();
        result.Should().HaveCount(3);
    }

    [Fact]
    public async Task GetAllAsync_ReturnsRestaurantsOrderedByName()
    {
        var result = await _service.GetAllAsync();
        result.Should().BeInAscendingOrder(r => r.Name);
    }

    // ── GetById ───────────────────────────────────────────────────────────────

    [Fact]
    public async Task GetByIdAsync_WithValidId_ReturnsRestaurantWithMenuItems()
    {
        var result = await _service.GetByIdAsync(1);

        result.Should().NotBeNull();
        result!.Name.Should().Be("La Bella Italia");
        result.MenuItems.Should().NotBeEmpty();
    }

    [Fact]
    public async Task GetByIdAsync_WithInvalidId_ReturnsNull()
    {
        var result = await _service.GetByIdAsync(9999);
        result.Should().BeNull();
    }

    // ── Create ────────────────────────────────────────────────────────────────

    [Fact]
    public async Task CreateAsync_PersistsRestaurantAndAssignsId()
    {
        var newRestaurant = new Restaurant
        {
            Name = "New Place",
            Address = "Test St 1",
            City = "Warsaw",
            Status = RestaurantStatus.Active
        };

        var created = await _service.CreateAsync(newRestaurant);

        created.Id.Should().BeGreaterThan(0);
        created.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
        created.CreatedByUserId.Should().Be("test-user");

        var all = await _service.GetAllAsync();
        all.Should().HaveCount(4);
        all.Should().Contain(r => r.Name == "New Place");
    }

    // ── Update ────────────────────────────────────────────────────────────────

    [Fact]
    public async Task UpdateAsync_ChangesPersistedValues()
    {
        var restaurant = await _service.GetByIdAsync(1);
        restaurant!.Name = "La Bella Italia Updated";
        restaurant.City = "Gdańsk";

        var updated = await _service.UpdateAsync(restaurant);

        updated.Name.Should().Be("La Bella Italia Updated");
        updated.City.Should().Be("Gdańsk");
        updated.UpdatedAt.Should().NotBeNull();
        updated.UpdatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
        updated.UpdatedByUserId.Should().Be("test-user");

        // Re-read to confirm persistence
        var reloaded = await _service.GetByIdAsync(1);
        reloaded!.Name.Should().Be("La Bella Italia Updated");
    }

    // ── Delete ────────────────────────────────────────────────────────────────

    [Fact]
    public async Task DeleteAsync_RemovesRestaurantFromDb()
    {
        // All seeded restaurants have orders (ON DELETE RESTRICT), so create a new one
        var newRestaurant = new Restaurant { Name = "Temp To Delete", Address = "A", City = "C" };
        var created = await _service.CreateAsync(newRestaurant);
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
    [InlineData("Italia", 1)]
    [InlineData("Sushi", 1)]
    [InlineData("Warsaw", 1)]
    [InlineData("SUSHI", 1)]    // case-insensitive
    [InlineData("notfound_xyz", 0)]
    public async Task SearchAsync_ReturnsMatchingResults(string term, int expectedCount)
    {
        var result = await _service.SearchAsync(term);
        result.Should().HaveCountGreaterThanOrEqualTo(expectedCount);
    }

    [Fact]
    public async Task SearchAsync_WithEmptyTerm_ReturnsAll()
    {
        var all = await _service.GetAllAsync();
        var result = await _service.SearchAsync(string.Empty);
        result.Should().HaveCount(all.Count);
    }

    [Fact]
    public async Task SearchAsync_ReturnsResultsOrderedByName()
    {
        var result = await _service.SearchAsync(string.Empty);
        result.Should().BeInAscendingOrder(r => r.Name);
    }
}
