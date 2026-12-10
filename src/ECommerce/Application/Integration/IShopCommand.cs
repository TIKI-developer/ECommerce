namespace ECommerce.Application.Integration;

public interface IShopCommand
{
    bool CanUndo => false;
    bool ChangesState => CanUndo;

    string Execute(ShopFacade facade);

    void Undo(ShopFacade facade)
    {
        ArgumentNullException.ThrowIfNull(facade);
        throw new InvalidOperationException("Эту команду нельзя отменить.");
    }
}
