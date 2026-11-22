using FluentAssertions;
using GastroSpot.Shared.Models;
using GastroSpot.Shared.Services;

namespace GastroSpot.Tests.Unit.Services;

public class RestaurantServiceTests
{
    private readonly MockRestaurantService _service;

    public RestaurantServiceTests()
    {
        _service = new MockRestaurantService();
    }

    [Fact]
    public async Task GetAllAsync_ShouldReturnThreeDefaultRestaurants()
    {
        var result = await _service.GetAllAsync();
        result.Should().HaveCount(3);
    }

    [Fact]
    public async Task GetAllAsync_ShouldReturnRestaurantsOrderedByName()
    {
        var result = await _service.GetAllAsync();
        result.Should().BeInAscendingOrder(r => r.Name);
    }

    [Fact]
    public async Task GetPageAsync_ShouldReturnRequestedPageAndTotalCount()
    {
        var result = await _service.GetPageAsync(2, 2);

        result.Items.Should().HaveCount(1);
        result.TotalCount.Should().Be(3);
        result.PageNumber.Should().Be(2);
        result.TotalPages.Should().Be(2);
    }

    [Fact]
    public async Task GetByIdAsync_WithValidId_ShouldReturnRestaurant()
    {
        var result = await _service.GetByIdAsync(1);
        result.Should().NotBeNull();
        result!.Id.Should().Be(1);
        result.Name.Should().NotBeEmpty();
    }

    [Fact]
    public async Task GetByIdAsync_WithInvalidId_ShouldReturnNull()
    {
        var result = await _service.GetByIdAsync(9999);
        result.Should().BeNull();
    }

    [Fact]
    public async Task CreateAsync_ShouldAddRestaurantAndAssignId()
    {
        var newRestaurant = new Restaurant
        {
            Name = "Test Restaurant",
            Address = "Test Address 1",
            City = "Test City",
            Status = RestaurantStatus.Active
        };
        var countBefore = (await _service.GetAllAsync()).Count;

        var created = await _service.CreateAsync(newRestaurant);

        created.Id.Should().BeGreaterThan(0);
        created.Name.Should().Be("Test Restaurant");
        created.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
        (await _service.GetAllAsync()).Should().HaveCount(countBefore + 1);
    }

    [Fact]
    public async Task UpdateAsync_ShouldModifyExistingRestaurant()
    {
        var restaurant = await _service.GetByIdAsync(1);
        restaurant!.Name = "Updated Name";
        restaurant.City = "Updated City";

        var updated = await _service.UpdateAsync(restaurant);

        updated.Name.Should().Be("Updated Name");
        updated.City.Should().Be("Updated City");
        updated.UpdatedAt.Should().NotBeNull();
        updated.UpdatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task DeleteAsync_ShouldRemoveRestaurant()
    {
        var countBefore = (await _service.GetAllAsync()).Count;
        await _service.DeleteAsync(1);
        (await _service.GetAllAsync()).Should().HaveCount(countBefore - 1);
        (await _service.GetByIdAsync(1)).Should().BeNull();
    }

    [Fact]
    public async Task DeleteAsync_WithNonExistentId_ShouldNotThrow()
    {
        var act = async () => await _service.DeleteAsync(9999);
        await act.Should().NotThrowAsync();
    }

    [Theory]
    [InlineData("Italian", 1)]
    [InlineData("Sushi", 1)]
    [InlineData("Warsaw", 1)]
    [InlineData("ITALIAN", 1)]
    [InlineData("xyz_not_found", 0)]
    public async Task SearchAsync_ShouldReturnMatchingResults(string searchTerm, int expectedMin)
    {
        var result = await _service.SearchAsync(searchTerm);
        result.Should().HaveCountGreaterThanOrEqualTo(expectedMin);
    }

    [Fact]
    public async Task SearchAsync_WithEmptyTerm_ShouldReturnAll()
    {
        var allCount = (await _service.GetAllAsync()).Count;
        var result = await _service.SearchAsync("");
        result.Should().HaveCount(allCount);
    }

    [Fact]
    public async Task CreateAsync_ShouldIncrementIdSequentially()
    {
        var first = await _service.CreateAsync(new Restaurant { Name = "R1", Address = "A1", City = "C1" });
        var second = await _service.CreateAsync(new Restaurant { Name = "R2", Address = "A2", City = "C2" });
        second.Id.Should().BeGreaterThan(first.Id);
    }
}
