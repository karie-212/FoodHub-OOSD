using System.Text.Json;
using FluentAssertions;
using FoodHub.Application.Orders;
using FoodHub.Domain.Entities;
using FoodHub.Domain.Exceptions;

namespace FoodHub.Tests.Domain;

public class R1_OneRestaurantPerOrderTests
{
    [Fact]
    public void AddItem_SameRestaurant_Succeeds()
    {
        var r = TestData.Restaurant();
        var cart = new Cart(Guid.NewGuid());

        cart.AddItem(r.AddMenuItem("Cơm", 40_000), 2);
        cart.AddItem(r.AddMenuItem("Trà", 5_000), 1);

        Assert.Equal(2, cart.Items.Count);
        Assert.Equal(r.Id, cart.RestaurantId);
        Assert.Equal(85_000, cart.Total);
    }

    [Fact]
    public void AddItem_DifferentRestaurant_Throws()
    {
        var quanA = TestData.Restaurant("A");
        var quanB = TestData.Restaurant("B");
        var cart = new Cart(Guid.NewGuid());
        cart.AddItem(quanA.AddMenuItem("Cơm", 40_000), 1);

        var ex = Assert.Throws<DomainException>(() => cart.AddItem(quanB.AddMenuItem("Bún", 45_000), 1));

        Assert.Equal("CART_DIFFERENT_RESTAURANT", ex.Code);
        Assert.Single(cart.Items);
        Assert.Equal(quanA.Id, cart.RestaurantId);
    }

    [Fact]
    public void RemoveAllItems_AllowsAnotherRestaurant()
    {
        var quanA = TestData.Restaurant("A");
        var quanB = TestData.Restaurant("B");
        var com = quanA.AddMenuItem("Cơm", 40_000);
        var cart = new Cart(Guid.NewGuid());
        cart.AddItem(com, 1);

        cart.RemoveItem(com.Id);
        cart.AddItem(quanB.AddMenuItem("Bún", 45_000), 1);

        Assert.Equal(quanB.Id, cart.RestaurantId);
    }

    [Fact]
    public void AddItem_ClosedRestaurant_Throws()
    {
        var r = TestData.Restaurant();
        var item = r.AddMenuItem("Phở", 50_000);
        r.Close();

        var ex = Assert.Throws<DomainException>(() => new Cart(Guid.NewGuid()).AddItem(item, 1));
        Assert.Equal("RESTAURANT_CLOSED", ex.Code);
    }

    [Fact]
    public void CreateOrder_RestaurantClosedAfterAdding_Throws()
    {
        var r = TestData.Restaurant();
        var cart = new Cart(Guid.NewGuid());
        cart.AddItem(r.AddMenuItem("Cơm", 40_000), 1);
        r.Close();

        var ex = Assert.Throws<DomainException>(() => Order.CreateFrom(cart, "Địa chỉ", "0911000001", 15_000));
        Assert.Equal("RESTAURANT_CLOSED", ex.Code);
    }

    [Fact]
    public void CreateOrder_EmptyCart_Throws()
    {
        var ex = Assert.Throws<DomainException>(() =>
            Order.CreateFrom(new Cart(Guid.NewGuid()), "Địa chỉ", "0911000001", 15_000));
        Assert.Equal("CART_EMPTY", ex.Code);
    }

    [Fact]
    public void Cancel_WhenPending_Succeeds()
    {
        var customer = TestData.Customer();
        var order = TestData.PendingOrder(customer);

        order.Cancel(customer.Id);

        Assert.Equal(OrderStatus.Cancelled, order.Status);
    }

    [Fact]
    public void Cancel_ByOtherCustomer_Throws()
    {
        var ex = Assert.Throws<DomainException>(() => TestData.PendingOrder().Cancel(Guid.NewGuid()));
        Assert.Equal("NOT_YOUR_ORDER", ex.Code);
    }

    [Fact]
    public void OrderDto_SerializedJson_DoesNotLeakDeliveryCode()
    {
        var customer = TestData.Customer();
        var order = TestData.PendingOrder(customer);
        var secretCode = order.GetDeliveryCodeFor(customer.Id);

        var json = JsonSerializer.Serialize(order.ToDto());

        json.Should().NotContain("deliveryCode", "OrderDto tuyệt đối không được chứa trường mã xác nhận (R3)");
        json.Should().NotContain($"\"{secretCode}\"");
    }
}
