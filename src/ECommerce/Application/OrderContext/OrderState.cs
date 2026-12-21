namespace ECommerce.Application.OrderContext;

public abstract class OrderState
{
    protected OrderState(Order context) => Context = context;

    protected Order Context { get; }
    public abstract string GetName();
    public abstract void Enter(Order order);
    public abstract void Exit(Order order);
    public abstract bool HandleAction(Order order, string action);

    internal static OrderState For(Order order, OrderStatus status) => status switch
    {
        OrderStatus.Pending => new CreatedState(order),
        OrderStatus.Paid => new PaidState(order),
        OrderStatus.Packed => new PackedState(order),
        OrderStatus.Shipped => new ShippedState(order),
        OrderStatus.Delivered => new DeliveredState(order),
        OrderStatus.Cancelled => new CancelledState(order),
        _ => throw new ArgumentOutOfRangeException(nameof(status))
    };

    protected static bool Is(string action, string expected) =>
        action.Equals(expected, StringComparison.OrdinalIgnoreCase);
}

public sealed class CreatedState(Order context) : OrderState(context)
{
    public override string GetName() => "Created";
    public override void Enter(Order order) { }
    public override void Exit(Order order) { }

    public override bool HandleAction(Order order, string action)
    {
        if (Is(action, "pay")) order.Status = OrderStatus.Paid;
        else if (Is(action, "cancel")) order.CancelFromState();
        else return false;
        return true;
    }
}

public sealed class PaidState(Order context) : OrderState(context)
{
    public override string GetName() => "Paid";
    public override void Enter(Order order) { }
    public override void Exit(Order order) { }

    public override bool HandleAction(Order order, string action)
    {
        if (Is(action, "pack")) order.Status = OrderStatus.Packed;
        else if (Is(action, "cancel")) order.CancelFromState();
        else return false;
        return true;
    }
}

public sealed class PackedState(Order context) : OrderState(context)
{
    public override string GetName() => "Packed";
    public override void Enter(Order order) { }
    public override void Exit(Order order) { }

    public override bool HandleAction(Order order, string action)
    {
        if (Is(action, "ship"))
        {
            if (!order.Delivery.IsAvailable(order))
            {
                throw new InvalidOperationException("Доставка недоступна; заказ не отправлен.");
            }

            order.Status = OrderStatus.Shipped;
        }
        else if (Is(action, "cancel")) order.CancelFromState();
        else return false;
        return true;
    }
}

public sealed class ShippedState(Order context) : OrderState(context)
{
    public override string GetName() => "Shipped";
    public override void Enter(Order order) { }
    public override void Exit(Order order) { }

    public override bool HandleAction(Order order, string action)
    {
        if (!Is(action, "deliver")) return false;
        order.Status = OrderStatus.Delivered;
        return true;
    }
}

public sealed class DeliveredState(Order context) : OrderState(context)
{
    public override string GetName() => "Delivered";
    public override void Enter(Order order) { }
    public override void Exit(Order order) { }
    public override bool HandleAction(Order order, string action) => false;
}

public sealed class CancelledState(Order context) : OrderState(context)
{
    public override string GetName() => "Cancelled";
    public override void Enter(Order order) { }
    public override void Exit(Order order) { }
    public override bool HandleAction(Order order, string action) => false;
}
