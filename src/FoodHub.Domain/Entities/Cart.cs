using FoodHub.Domain.Exceptions;

namespace FoodHub.Domain.Entities;

public class Cart
{
    public const int MaxQuantityPerItem = 99;

    private readonly List<CartItem> _items = [];

    private Cart() { }

    public Cart(Guid customerId)
    {
        CustomerId = customerId;
    }

    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid CustomerId { get; private set; }
    public Guid? RestaurantId { get; private set; }

    public IReadOnlyCollection<CartItem> Items => _items.AsReadOnly();
    public bool IsEmpty => _items.Count == 0;
    public decimal Total => _items.Sum(i => i.Subtotal);

    public void AddItem(MenuItem menuItem, int quantity)
    {
        ValidateQuantity(quantity);

        if (!menuItem.Restaurant.IsOpen)
            throw new DomainException("RESTAURANT_CLOSED", $"Quán \"{menuItem.Restaurant.Name}\" đang đóng cửa.");
        if (!menuItem.IsAvailable)
            throw new DomainException("MENU_ITEM_UNAVAILABLE", $"Món \"{menuItem.Name}\" đã ngừng bán.");

        if (RestaurantId is not null && RestaurantId != menuItem.RestaurantId)
            throw new DomainException("CART_DIFFERENT_RESTAURANT",
                "Giỏ hàng chỉ chứa món của một quán. Hãy xoá giỏ hiện tại để chọn món của quán khác.");

        var existing = _items.FirstOrDefault(i => i.MenuItemId == menuItem.Id);
        if (existing is not null)
        {
            ValidateQuantity(existing.Quantity + quantity);
            existing.Quantity += quantity;
        }
        else
        {
            _items.Add(new CartItem(menuItem, quantity));
        }

        RestaurantId = menuItem.RestaurantId;
    }

    public void UpdateQuantity(Guid menuItemId, int quantity)
    {
        if (quantity == 0)
        {
            RemoveItem(menuItemId);
            return;
        }

        ValidateQuantity(quantity);
        GetItem(menuItemId).Quantity = quantity;
    }

    public void RemoveItem(Guid menuItemId)
    {
        _items.Remove(GetItem(menuItemId));
        if (_items.Count == 0)
            RestaurantId = null;
    }

    public void Clear()
    {
        _items.Clear();
        RestaurantId = null;
    }

    private CartItem GetItem(Guid menuItemId) =>
        _items.FirstOrDefault(i => i.MenuItemId == menuItemId)
        ?? throw new DomainException("CART_ITEM_NOT_FOUND", "Món này không có trong giỏ hàng.");

    private static void ValidateQuantity(int quantity)
    {
        if (quantity is < 1 or > MaxQuantityPerItem)
            throw new DomainException("VALIDATION_ERROR", $"Số lượng phải từ 1 đến {MaxQuantityPerItem}.");
    }
}
