namespace ECommerce.Application.Integration;

public sealed class SimulationControlCommand(string operation) : IShopCommand
{
    public string Operation { get; } = operation;

    public string Execute(ShopFacade facade) => Operation;
}
