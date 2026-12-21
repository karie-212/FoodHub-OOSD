using System.Security.Cryptography;
using FoodHub.Domain.Common;
using FoodHub.Domain.Exceptions;

namespace FoodHub.Domain.Entities;

public partial class Order
{
    public static Order CreateFrom(
        Cart cart,
        string deliveryAddress,
        string phone,
        decimal shippingFee,
        DateTime? utcNow = null)
    {
        if (cart.IsEmpty)
            throw new DomainException("CART_EMPTY", "Giỏ hàng đang trống.");

        var restaurants = cart.Items.Select(i => i.MenuItem.Restaurant).DistinctBy(r => r.Id).ToList();
        if (restaurants.Count != 1)
            throw new DomainException("ORDER_MULTIPLE_RESTAURANTS", "Mỗi đơn chỉ được gồm món của một quán.");

        var restaurant = restaurants[0];
        if (!restaurant.IsOpen)
            throw new DomainException("RESTAURANT_CLOSED", $"Quán \"{restaurant.Name}\" đang đóng cửa.");

        var unavailable = cart.Items.FirstOrDefault(i => !i.MenuItem.IsAvailable);
        if (unavailable is not null)
            throw new DomainException("MENU_ITEM_UNAVAILABLE",
                $"Món \"{unavailable.MenuItem.Name}\" đã ngừng bán, vui lòng cập nhật giỏ hàng.");

        if (shippingFee < 0)
            throw new DomainException("VALIDATION_ERROR", "Phí ship không hợp lệ.");

        var order = new Order
        {
            CustomerId = cart.CustomerId,
            RestaurantId = restaurant.Id,
            Restaurant = restaurant,
            DeliveryAddress = Guard.NotBlank(deliveryAddress, "Địa chỉ giao hàng", 250),
            Phone = Guard.Phone(phone, "Số điện thoại nhận hàng"),
            ShippingFee = shippingFee,
            Status = OrderStatus.Pending,
            CreatedAt = utcNow ?? DateTime.UtcNow,
        };

        foreach (var item in cart.Items)
            order._items.Add(new OrderItem(item.MenuItemId, item.MenuItem.Name, item.MenuItem.Price, item.Quantity));

        order._deliveryCode = GenerateDeliveryCode();
        return order;
    }

    public void Cancel(Guid customerId)
    {
        EnsureCustomer(customerId);
        EnsureStatus(OrderStatus.Pending, "Chỉ huỷ được đơn khi quán chưa xác nhận.");
        Status = OrderStatus.Cancelled;
        CancelReason = "Khách huỷ đơn";
    }

    public string GetDeliveryCodeFor(Guid customerId)
    {
        EnsureCustomer(customerId);
        return _deliveryCode;
    }

    private static string GenerateDeliveryCode() =>
        RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
}
