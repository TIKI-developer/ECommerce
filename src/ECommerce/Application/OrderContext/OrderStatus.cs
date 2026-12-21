namespace ECommerce.Application.OrderContext
{
    public enum OrderStatus
    {
        Pending = 0,
        Created = Pending,
        Paid = 1,
        Shipped = 2,
        Delivered = 3,
        Cancelled = 4,
        Packed = 5
    }
}
