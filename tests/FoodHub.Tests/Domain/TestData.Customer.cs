using FoodHub.Domain.Entities;

namespace FoodHub.Tests.Domain;

internal static partial class TestData
{
    public static Order PendingOrder(Customer? customer = null, Restaurant? restaurant = null)
    {
        restaurant ??= Restaurant();
        var item = restaurant.MenuItems.FirstOrDefault() ?? restaurant.AddMenuItem("Món 1", 30_000);
        var cart = new Cart((customer ?? Customer()).Id);
        cart.AddItem(item, 1);
        return Order.CreateFrom(cart, "Địa chỉ giao", "0911000001", 15_000);
    }
}
