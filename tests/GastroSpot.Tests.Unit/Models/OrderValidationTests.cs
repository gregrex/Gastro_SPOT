using System.ComponentModel.DataAnnotations;
using FluentAssertions;
using GastroSpot.Shared.Models;

namespace GastroSpot.Tests.Unit.Models;

/// <summary>
/// Rozszerzone testy walidacji modelu Order — pokrycie dodatkowych pól (TableNumber, Phone, itd.)
/// </summary>
public class OrderExtendedValidationTests
{
    private static IList<ValidationResult> Validate(object model)
    {
        var ctx = new ValidationContext(model, null, null);
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, ctx, results, validateAllProperties: true);
        return results;
    }

    private static Order ValidOrder() => new()
    {
        RestaurantId = 1,
        CustomerName = "Jan Kowalski",
        Status = OrderStatus.Pending,
        Type = OrderType.DineIn
    };

    // ── RestaurantId ───────────────────────────────────────────────────────────

    [Fact]
    public void Order_WhenRestaurantIdIsZero_FailsValidation()
    {
        var order = ValidOrder();
        order.RestaurantId = 0;

        var results = Validate(order);
        results.Should().Contain(r => r.MemberNames.Contains(nameof(Order.RestaurantId)));
    }

    [Fact]
    public void Order_WhenRestaurantIdIsNegative_FailsValidation()
    {
        var order = ValidOrder();
        order.RestaurantId = -5;

        var results = Validate(order);
        results.Should().Contain(r => r.MemberNames.Contains(nameof(Order.RestaurantId)));
    }

    [Fact]
    public void Order_WhenRestaurantIdIsPositive_PassesValidation()
    {
        var order = ValidOrder();
        var results = Validate(order);
        results.Should().NotContain(r => r.MemberNames.Contains(nameof(Order.RestaurantId)));
    }

    // ── CustomerName ───────────────────────────────────────────────────────────

    [Fact]
    public void Order_WhenCustomerNameIsEmpty_FailsValidation()
    {
        var order = ValidOrder();
        order.CustomerName = string.Empty;

        var results = Validate(order);
        results.Should().Contain(r => r.MemberNames.Contains(nameof(Order.CustomerName)));
    }

    [Fact]
    public void Order_WhenCustomerNameIsSingleChar_FailsValidation()
    {
        var order = ValidOrder();
        order.CustomerName = "X";

        var results = Validate(order);
        results.Should().Contain(r => r.MemberNames.Contains(nameof(Order.CustomerName)));
    }

    [Fact]
    public void Order_WhenCustomerNameExceeds100Chars_FailsValidation()
    {
        var order = ValidOrder();
        order.CustomerName = new string('A', 101);

        var results = Validate(order);
        results.Should().Contain(r => r.MemberNames.Contains(nameof(Order.CustomerName)));
    }

    // ── TableNumber ────────────────────────────────────────────────────────────

    [Fact]
    public void Order_WhenTableNumberIsNegative_FailsValidation()
    {
        var order = ValidOrder();
        order.TableNumber = -1;

        var results = Validate(order);
        results.Should().Contain(r => r.MemberNames.Contains(nameof(Order.TableNumber)));
    }

    [Fact]
    public void Order_WhenTableNumberIsAbove999_FailsValidation()
    {
        var order = ValidOrder();
        order.TableNumber = 1000;

        var results = Validate(order);
        results.Should().Contain(r => r.MemberNames.Contains(nameof(Order.TableNumber)));
    }

    [Fact]
    public void Order_WhenTableNumberIsZero_PassesValidation()
    {
        var order = ValidOrder();
        order.TableNumber = 0;

        var results = Validate(order);
        results.Should().NotContain(r => r.MemberNames.Contains(nameof(Order.TableNumber)));
    }

    // ── CustomerPhone ──────────────────────────────────────────────────────────

    [Fact]
    public void Order_WhenCustomerPhoneExceeds30Chars_FailsValidation()
    {
        var order = ValidOrder();
        order.CustomerPhone = new string('1', 31);

        var results = Validate(order);
        results.Should().Contain(r => r.MemberNames.Contains(nameof(Order.CustomerPhone)));
    }

    // ── SpecialInstructions ────────────────────────────────────────────────────

    [Fact]
    public void Order_WhenSpecialInstructionsExceeds1000Chars_FailsValidation()
    {
        var order = ValidOrder();
        order.SpecialInstructions = new string('X', 1001);

        var results = Validate(order);
        results.Should().Contain(r => r.MemberNames.Contains(nameof(Order.SpecialInstructions)));
    }

    // ── DeliveryAddress ────────────────────────────────────────────────────────

    [Fact]
    public void Order_WhenDeliveryAddressExceeds500Chars_FailsValidation()
    {
        var order = ValidOrder();
        order.DeliveryAddress = new string('A', 501);

        var results = Validate(order);
        results.Should().Contain(r => r.MemberNames.Contains(nameof(Order.DeliveryAddress)));
    }

    // ── Full valid order ───────────────────────────────────────────────────────

    [Fact]
    public void Order_WhenAllFieldsValid_PassesValidation()
    {
        var order = new Order
        {
            RestaurantId = 1,
            CustomerName = "Jan Kowalski",
            CustomerPhone = "+48 600 100 200",
            CustomerEmail = "jan@example.com",
            Status = OrderStatus.Pending,
            Type = OrderType.DineIn,
            TableNumber = 5,
            SpecialInstructions = "Bez cebuli",
            DeliveryAddress = "ul. Testowa 1"
        };

        var results = Validate(order);
        results.Should().BeEmpty();
    }
}
