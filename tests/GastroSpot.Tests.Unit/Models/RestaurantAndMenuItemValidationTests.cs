using System.ComponentModel.DataAnnotations;
using FluentAssertions;
using GastroSpot.Shared.Models;

namespace GastroSpot.Tests.Unit.Models;

/// <summary>
/// Weryfikuje atrybuty DataAnnotations na modelach Restaurant i MenuItem.
/// </summary>
public class RestaurantAndMenuItemValidationTests
{
    private static IList<ValidationResult> Validate(object model)
    {
        var ctx = new ValidationContext(model, null, null);
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, ctx, results, validateAllProperties: true);
        return results;
    }

    // ════════════════════════════════════════════════════════════
    // Restaurant
    // ════════════════════════════════════════════════════════════

    private static Restaurant ValidRestaurant() => new()
    {
        Name = "Test Restaurant",
        Address = "ul. Testowa 1",
        City = "Warszawa"
    };

    [Fact]
    public void Restaurant_WhenNameIsEmpty_FailsValidation()
    {
        var r = ValidRestaurant();
        r.Name = string.Empty;
        Validate(r).Should().Contain(v => v.MemberNames.Contains(nameof(Restaurant.Name)));
    }

    [Fact]
    public void Restaurant_WhenNameExceeds100Chars_FailsValidation()
    {
        var r = ValidRestaurant();
        r.Name = new string('A', 101);
        Validate(r).Should().Contain(v => v.MemberNames.Contains(nameof(Restaurant.Name)));
    }

    [Fact]
    public void Restaurant_WhenAddressIsEmpty_FailsValidation()
    {
        var r = ValidRestaurant();
        r.Address = string.Empty;
        Validate(r).Should().Contain(v => v.MemberNames.Contains(nameof(Restaurant.Address)));
    }

    [Fact]
    public void Restaurant_WhenCityIsEmpty_FailsValidation()
    {
        var r = ValidRestaurant();
        r.City = string.Empty;
        Validate(r).Should().Contain(v => v.MemberNames.Contains(nameof(Restaurant.City)));
    }

    [Fact]
    public void Restaurant_WhenEmailIsInvalid_FailsValidation()
    {
        var r = ValidRestaurant();
        r.Email = "not-an-email";
        Validate(r).Should().Contain(v => v.MemberNames.Contains(nameof(Restaurant.Email)));
    }

    [Fact]
    public void Restaurant_WhenWebsiteIsNotUrl_FailsValidation()
    {
        var r = ValidRestaurant();
        r.Website = "not a url";
        Validate(r).Should().Contain(v => v.MemberNames.Contains(nameof(Restaurant.Website)));
    }

    [Fact]
    public void Restaurant_WhenImageUrlIsNotUrl_FailsValidation()
    {
        var r = ValidRestaurant();
        r.ImageUrl = "javascript:alert(1)";
        Validate(r).Should().Contain(v => v.MemberNames.Contains(nameof(Restaurant.ImageUrl)));
    }

    [Fact]
    public void Restaurant_WhenImageUrlIsValidHttps_PassesValidation()
    {
        var r = ValidRestaurant();
        r.ImageUrl = "https://example.com/image.jpg";
        Validate(r).Should().NotContain(v => v.MemberNames.Contains(nameof(Restaurant.ImageUrl)));
    }

    [Fact]
    public void Restaurant_WhenImageUrlExceeds2048Chars_FailsValidation()
    {
        var r = ValidRestaurant();
        r.ImageUrl = "https://example.com/" + new string('x', 2030);
        Validate(r).Should().Contain(v => v.MemberNames.Contains(nameof(Restaurant.ImageUrl)));
    }

    [Fact]
    public void Restaurant_WhenAllRequiredFieldsValid_PassesValidation()
    {
        var r = ValidRestaurant();
        Validate(r).Should().BeEmpty();
    }

    // ════════════════════════════════════════════════════════════
    // MenuItem
    // ════════════════════════════════════════════════════════════

    private static MenuItem ValidMenuItem() => new()
    {
        RestaurantId = 1,
        Name = "Burger",
        Price = 25.99m,
        Category = MenuCategory.Main
    };

    [Fact]
    public void MenuItem_WhenNameIsEmpty_FailsValidation()
    {
        var m = ValidMenuItem();
        m.Name = string.Empty;
        Validate(m).Should().Contain(v => v.MemberNames.Contains(nameof(MenuItem.Name)));
    }

    [Fact]
    public void MenuItem_WhenPriceIsZero_FailsValidation()
    {
        var m = ValidMenuItem();
        m.Price = 0m;
        Validate(m).Should().Contain(v => v.MemberNames.Contains(nameof(MenuItem.Price)));
    }

    [Fact]
    public void MenuItem_WhenPriceIsNegative_FailsValidation()
    {
        var m = ValidMenuItem();
        m.Price = -1m;
        Validate(m).Should().Contain(v => v.MemberNames.Contains(nameof(MenuItem.Price)));
    }

    [Fact]
    public void MenuItem_WhenPriceExceedsMaximum_FailsValidation()
    {
        var m = ValidMenuItem();
        m.Price = 10001m;
        Validate(m).Should().Contain(v => v.MemberNames.Contains(nameof(MenuItem.Price)));
    }

    [Fact]
    public void MenuItem_WhenImageUrlIsNotUrl_FailsValidation()
    {
        var m = ValidMenuItem();
        m.ImageUrl = "not-a-url";
        Validate(m).Should().Contain(v => v.MemberNames.Contains(nameof(MenuItem.ImageUrl)));
    }

    [Fact]
    public void MenuItem_WhenImageUrlIsValidHttps_PassesValidation()
    {
        var m = ValidMenuItem();
        m.ImageUrl = "https://cdn.example.com/burger.png";
        Validate(m).Should().NotContain(v => v.MemberNames.Contains(nameof(MenuItem.ImageUrl)));
    }

    [Fact]
    public void MenuItem_WhenAllFieldsValid_PassesValidation()
    {
        var m = ValidMenuItem();
        Validate(m).Should().BeEmpty();
    }

    // ── Nowe walidacje z audytu (MinimumLength, PreparationTime Range) ────────

    [Fact]
    public void MenuItem_WhenNameIsSingleChar_FailsValidation()
    {
        var m = ValidMenuItem();
        m.Name = "A";
        Validate(m).Should().Contain(v => v.MemberNames.Contains(nameof(MenuItem.Name)));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1000)]
    public void MenuItem_WhenPreparationTimeOutOfRange_FailsValidation(int minutes)
    {
        var m = ValidMenuItem();
        m.PreparationTime = minutes;
        Validate(m).Should().Contain(v => v.MemberNames.Contains(nameof(MenuItem.PreparationTime)));
    }

    [Fact]
    public void MenuItem_WhenPreparationTimeInRange_PassesValidation()
    {
        var m = ValidMenuItem();
        m.PreparationTime = 15;
        Validate(m).Should().NotContain(v => v.MemberNames.Contains(nameof(MenuItem.PreparationTime)));
    }

    // ── Nowe walidacje Restaurant (MinimumLength, PostalCode regex, Capacity) ─

    [Fact]
    public void Restaurant_WhenNameIsSingleChar_FailsValidation()
    {
        var r = ValidRestaurant();
        r.Name = "A";
        Validate(r).Should().Contain(v => v.MemberNames.Contains(nameof(Restaurant.Name)));
    }

    [Theory]
    [InlineData("1234")]
    [InlineData("12-34")]
    [InlineData("AB-CDE")]
    [InlineData("12345")]
    public void Restaurant_WhenPostalCodeIsInvalidFormat_FailsValidation(string code)
    {
        var r = ValidRestaurant();
        r.PostalCode = code;
        Validate(r).Should().Contain(v => v.MemberNames.Contains(nameof(Restaurant.PostalCode)));
    }

    [Fact]
    public void Restaurant_WhenPostalCodeIsValidPolishFormat_PassesValidation()
    {
        var r = ValidRestaurant();
        r.PostalCode = "00-001";
        Validate(r).Should().NotContain(v => v.MemberNames.Contains(nameof(Restaurant.PostalCode)));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(10000)]
    public void Restaurant_WhenCapacityOutOfRange_FailsValidation(int capacity)
    {
        var r = ValidRestaurant();
        r.Capacity = capacity;
        Validate(r).Should().Contain(v => v.MemberNames.Contains(nameof(Restaurant.Capacity)));
    }

    [Fact]
    public void Restaurant_WhenCapacityInRange_PassesValidation()
    {
        var r = ValidRestaurant();
        r.Capacity = 100;
        Validate(r).Should().NotContain(v => v.MemberNames.Contains(nameof(Restaurant.Capacity)));
    }
}
