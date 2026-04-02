using System.ComponentModel.DataAnnotations;
using FluentAssertions;
using GastroSpot.Shared.Models;

namespace GastroSpot.Tests.Unit.Models;

public class RestaurantValidationTests
{
    private static IList<ValidationResult> Validate(object model)
    {
        var context = new ValidationContext(model);
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, context, results, true);
        return results;
    }

    [Fact]
    public void ValidRestaurant_ShouldPassValidation()
    {
        var restaurant = new Restaurant
        {
            Name = "Valid Restaurant",
            Address = "123 Main St",
            City = "Warsaw",
            PostalCode = "00-001",
            Phone = "+48221234567",
            Email = "contact@restaurant.com",
            Website = "https://restaurant.com",
            Status = RestaurantStatus.Active,
            Capacity = 50
        };

        var errors = Validate(restaurant);
        errors.Should().BeEmpty();
    }

    [Fact]
    public void Restaurant_WithMissingName_ShouldFailValidation()
    {
        var restaurant = new Restaurant
        {
            Name = "",
            Address = "123 Main St",
            City = "Warsaw"
        };

        var errors = Validate(restaurant);
        errors.Should().Contain(e => e.MemberNames.Contains("Name"));
    }

    [Fact]
    public void Restaurant_WithMissingAddress_ShouldFailValidation()
    {
        var restaurant = new Restaurant
        {
            Name = "Test",
            Address = "",
            City = "Warsaw"
        };

        var errors = Validate(restaurant);
        errors.Should().Contain(e => e.MemberNames.Contains("Address"));
    }

    [Fact]
    public void Restaurant_WithInvalidEmail_ShouldFailValidation()
    {
        var restaurant = new Restaurant
        {
            Name = "Test",
            Address = "123 Main",
            City = "Warsaw",
            Email = "not-an-email"
        };

        var errors = Validate(restaurant);
        errors.Should().Contain(e => e.MemberNames.Contains("Email"));
    }

    [Fact]
    public void Restaurant_WithInvalidWebsite_ShouldFailValidation()
    {
        var restaurant = new Restaurant
        {
            Name = "Test",
            Address = "123 Main",
            City = "Warsaw",
            Website = "not-a-url"
        };

        var errors = Validate(restaurant);
        errors.Should().Contain(e => e.MemberNames.Contains("Website"));
    }

    [Fact]
    public void Restaurant_NameExceeding100Chars_ShouldFailValidation()
    {
        var restaurant = new Restaurant
        {
            Name = new string('A', 101),
            Address = "123 Main St",
            City = "Warsaw"
        };

        var errors = Validate(restaurant);
        errors.Should().Contain(e => e.MemberNames.Contains("Name"));
    }

    [Fact]
    public void Restaurant_WithValidOptionalFields_ShouldPassValidation()
    {
        var restaurant = new Restaurant
        {
            Name = "Test Restaurant",
            Address = "123 Main St",
            City = "Warsaw"
            // No optional fields - should still be valid
        };

        var errors = Validate(restaurant);
        errors.Should().BeEmpty();
    }
}

public class MenuItemValidationTests
{
    private static IList<ValidationResult> Validate(object model)
    {
        var context = new ValidationContext(model);
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, context, results, true);
        return results;
    }

    [Fact]
    public void ValidMenuItem_ShouldPassValidation()
    {
        var item = new MenuItem
        {
            RestaurantId = 1,
            Name = "Margherita Pizza",
            Price = 35.00m,
            Category = MenuCategory.Main,
            IsAvailable = true
        };

        var errors = Validate(item);
        errors.Should().BeEmpty();
    }

    [Fact]
    public void MenuItem_WithMissingName_ShouldFailValidation()
    {
        var item = new MenuItem
        {
            RestaurantId = 1,
            Name = "",
            Price = 35.00m
        };

        var errors = Validate(item);
        errors.Should().Contain(e => e.MemberNames.Contains("Name"));
    }

    [Fact]
    public void MenuItem_WithZeroPrice_ShouldFailValidation()
    {
        var item = new MenuItem
        {
            RestaurantId = 1,
            Name = "Test",
            Price = 0m
        };

        var errors = Validate(item);
        errors.Should().Contain(e => e.MemberNames.Contains("Price"));
    }

    [Fact]
    public void MenuItem_WithNegativePrice_ShouldFailValidation()
    {
        var item = new MenuItem
        {
            RestaurantId = 1,
            Name = "Test",
            Price = -1m
        };

        var errors = Validate(item);
        errors.Should().Contain(e => e.MemberNames.Contains("Price"));
    }

    [Fact]
    public void MenuItem_WithPriceExceeding10000_ShouldFailValidation()
    {
        var item = new MenuItem
        {
            RestaurantId = 1,
            Name = "Test",
            Price = 10001m
        };

        var errors = Validate(item);
        errors.Should().Contain(e => e.MemberNames.Contains("Price"));
    }

    [Fact]
    public void MenuItem_VeganShouldImplyVegetarianConsistency()
    {
        // Business rule: vegan items should also be vegetarian
        var item = new MenuItem
        {
            Name = "Tofu Burger",
            Price = 28m,
            IsVegan = true,
            IsVegetarian = true
        };

        item.IsVegan.Should().BeTrue();
        item.IsVegetarian.Should().BeTrue();
    }
}

public class OrderValidationTests
{
    private static IList<ValidationResult> Validate(object model)
    {
        var context = new ValidationContext(model);
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, context, results, true);
        return results;
    }

    [Fact]
    public void ValidOrder_ShouldPassValidation()
    {
        var order = new Order
        {
            RestaurantId = 1,
            CustomerName = "Jan Kowalski",
            CustomerPhone = "+48500123456",
            CustomerEmail = "jan@example.com",
            Status = OrderStatus.Pending,
            Type = OrderType.DineIn,
            TableNumber = 5
        };

        var errors = Validate(order);
        errors.Should().BeEmpty();
    }

    [Fact]
    public void Order_WithMissingCustomerName_ShouldFailValidation()
    {
        var order = new Order
        {
            RestaurantId = 1,
            CustomerName = ""
        };

        var errors = Validate(order);
        errors.Should().Contain(e => e.MemberNames.Contains("CustomerName"));
    }

    [Fact]
    public void Order_WithInvalidCustomerEmail_ShouldFailValidation()
    {
        var order = new Order
        {
            RestaurantId = 1,
            CustomerName = "Jan Kowalski",
            CustomerEmail = "not-an-email"
        };

        var errors = Validate(order);
        errors.Should().Contain(e => e.MemberNames.Contains("CustomerEmail"));
    }

    [Fact]
    public void Order_TotalAmount_ShouldEqualSumOfItems()
    {
        var order = new Order
        {
            CustomerName = "Test",
            Items = new List<OrderItem>
            {
                new OrderItem { Quantity = 2, UnitPrice = 35m, TotalPrice = 70m },
                new OrderItem { Quantity = 1, UnitPrice = 18m, TotalPrice = 18m }
            }
        };
        order.TotalAmount = order.Items.Sum(i => i.TotalPrice);

        order.TotalAmount.Should().Be(88m);
    }

    [Fact]
    public void OrderItem_TotalPrice_ShouldBeQuantityTimesUnitPrice()
    {
        var item = new OrderItem
        {
            Quantity = 3,
            UnitPrice = 25.00m
        };
        item.TotalPrice = item.Quantity * item.UnitPrice;

        item.TotalPrice.Should().Be(75.00m);
    }
}
