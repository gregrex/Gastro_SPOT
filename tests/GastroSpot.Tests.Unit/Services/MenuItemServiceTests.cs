using FluentAssertions;
using GastroSpot.Shared.Models;
using GastroSpot.Shared.Services;

namespace GastroSpot.Tests.Unit.Services;

public class MenuItemServiceTests
{
    private readonly MockMenuItemService _service;

    public MenuItemServiceTests()
    {
        _service = new MockMenuItemService();
    }

    [Fact]
    public async Task GetByRestaurantIdAsync_WithRestaurant1_ShouldReturn3Items()
    {
        var result = await _service.GetByRestaurantIdAsync(1);
        result.Should().HaveCount(3); // Margherita, Tiramisu, Bruschetta
    }

    [Fact]
    public async Task GetPageAsync_ShouldFilterAndReturnTotalCount()
    {
        var result = await _service.GetPageAsync(1, 1, restaurantId: 1, searchTerm: "pizza");

        result.Items.Should().ContainSingle();
        result.Items[0].Name.Should().Be("Margherita Pizza");
        result.TotalCount.Should().Be(1);
    }

    [Fact]
    public async Task GetByRestaurantIdAsync_ShouldOrderByCategoryThenName()
    {
        var result = await _service.GetByRestaurantIdAsync(1);
        // Items should be ordered by Category (enum order) then Name
        result.Should().NotBeEmpty();
        for (int i = 1; i < result.Count; i++)
        {
            var prev = result[i - 1];
            var curr = result[i];
            if (prev.Category == curr.Category)
                prev.Name.CompareTo(curr.Name).Should().BeLessThanOrEqualTo(0);
            else
                ((int)prev.Category).Should().BeLessThanOrEqualTo((int)curr.Category);
        }
    }

    [Fact]
    public async Task GetByRestaurantIdAsync_WithNonExistentRestaurant_ShouldReturnEmpty()
    {
        var result = await _service.GetByRestaurantIdAsync(9999);
        result.Should().BeEmpty();
    }

    [Fact]
    public async Task GetByIdAsync_WithValidId_ShouldReturnMenuItem()
    {
        var result = await _service.GetByIdAsync(1);
        result.Should().NotBeNull();
        result!.Name.Should().Be("Margherita Pizza");
        result.Price.Should().Be(35.00m);
    }

    [Fact]
    public async Task GetByIdAsync_WithInvalidId_ShouldReturnNull()
    {
        var result = await _service.GetByIdAsync(9999);
        result.Should().BeNull();
    }

    [Fact]
    public async Task CreateAsync_ShouldAddMenuItemAndAssignId()
    {
        var newItem = new MenuItem
        {
            RestaurantId = 1,
            Name = "New Dish",
            Price = 25.00m,
            Category = MenuCategory.Main,
            IsAvailable = true
        };

        var created = await _service.CreateAsync(newItem);

        created.Id.Should().BeGreaterThan(0);
        created.Name.Should().Be("New Dish");
        created.Price.Should().Be(25.00m);
        created.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task UpdateAsync_ShouldModifyExistingMenuItem()
    {
        var item = await _service.GetByIdAsync(1);
        item!.Price = 45.00m;
        item.IsAvailable = false;

        var updated = await _service.UpdateAsync(item);

        updated.Price.Should().Be(45.00m);
        updated.IsAvailable.Should().BeFalse();
        updated.UpdatedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task DeleteAsync_ShouldRemoveMenuItem()
    {
        var itemsBefore = await _service.GetByRestaurantIdAsync(1);
        var countBefore = itemsBefore.Count;

        await _service.DeleteAsync(1);

        var itemsAfter = await _service.GetByRestaurantIdAsync(1);
        itemsAfter.Should().HaveCount(countBefore - 1);
        (await _service.GetByIdAsync(1)).Should().BeNull();
    }

    [Theory]
    [InlineData(1, "Pizza", 1)]
    [InlineData(1, "bruschetta", 1)]
    [InlineData(1, "xyz_not_found", 0)]
    public async Task SearchAsync_ShouldReturnMatchingResults(int restaurantId, string term, int expectedMin)
    {
        var result = await _service.SearchAsync(restaurantId, term);
        result.Should().HaveCountGreaterThanOrEqualTo(expectedMin);
    }

    [Fact]
    public async Task SearchAsync_WithEmptyTerm_ShouldReturnAllForRestaurant()
    {
        var allCount = (await _service.GetByRestaurantIdAsync(1)).Count;
        var result = await _service.SearchAsync(1, "");
        result.Should().HaveCount(allCount);
    }

    [Fact]
    public async Task MenuItemsForRestaurant2_ShouldBeSushiItems()
    {
        var result = await _service.GetByRestaurantIdAsync(2);
        result.Should().HaveCount(2);
        result.Should().Contain(m => m.Name == "California Roll");
        result.Should().Contain(m => m.Name == "Miso Soup");
    }

    [Fact]
    public async Task VegetarianItems_ShouldHaveCorrectFlag()
    {
        var pizzaItem = await _service.GetByIdAsync(1);
        pizzaItem!.IsVegetarian.Should().BeTrue();

        // California Roll is NOT vegetarian
        var californiaRoll = await _service.GetByIdAsync(4);
        californiaRoll!.IsVegetarian.Should().BeFalse();
    }
}
