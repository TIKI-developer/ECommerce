using ECommerce.Application.DeliveryContext;
using ECommerce.Application.Integration;
using ECommerce.Application.ProductContext;
using ECommerce.Application.ProductContext.Dto;
using ECommerce.Application.ProductContext.Factories;
using ECommerce.Shared.ValueObjects;

namespace ECommerce.Application.Simulation;

public interface IShopSimulation
{
    ShopFacade Facade { get; }
    int ParticipantCount { get; }
    int TurnNumber { get; }
    int CompletedOrderCount { get; }
    decimal Turnover { get; }
    decimal RemainingBudget { get; }
    void SetStartingBudget(decimal budget);
    void SetTurnLimit(int turnLimit);
}

public interface IBusinessRules
{
    void Setup(IShopSimulation system);
    bool CheckVictory(IShopSimulation system);
    bool CheckDefeat(IShopSimulation system);
    int GetMaxOrdersPerTurn();
    decimal GetStartingBudget();
    IDelivery CreateDelivery(string region = "Default");
}

public sealed class B2CRules : IBusinessRules
{
    public int TargetOrders { get; init; } = 20;
    public decimal StartingBudget { get; init; } = 250_000m;
    public int MaxOrdersPerTurn => 1;

    public void Setup(IShopSimulation system)
    {
        ArgumentNullException.ThrowIfNull(system);
        AddProducts(system.Facade, [
            ("bread", "Bread", 120m, 2, 0.4m),
            ("milk", "Milk", 150m, 2, 1m),
            ("tshirt", "T-shirt", 900m, 2, 0.2m),
            ("jacket", "Jacket", 3_500m, 2, 1.2m),
            ("smartphone", "Phone", 12_000m, 3, 0.3m),
            ("laptop", "Laptop", 35_000m, 2, 2m),
            ("bread", "Wholegrain bread", 180m, 3, 0.5m),
            ("milk", "Oat milk", 220m, 1, 1m),
            ("tshirt", "Cotton shirt", 1_200m, 2, 0.25m),
            ("jacket", "Rain jacket", 4_000m, 2, 1.1m)
        ]);
        system.SetStartingBudget(StartingBudget);
        system.SetTurnLimit(100);
    }

    public bool CheckVictory(IShopSimulation system) => system.CompletedOrderCount >= TargetOrders;

    public bool CheckDefeat(IShopSimulation system) =>
        system.RemainingBudget <= 0m || system.Facade.Warehouse.Products.All(product => product.Quantity.Value == 0);

    public int GetMaxOrdersPerTurn() => MaxOrdersPerTurn;
    public decimal GetStartingBudget() => StartingBudget;
    public IDelivery CreateDelivery(string region = "Default") => new CourierDeliver(region);

    internal static void AddProducts(ShopFacade facade,
        IEnumerable<(string Type, string Name, decimal Price, int Quantity, decimal Weight)> products)
    {
        foreach (var item in products)
        {
            ProductFactory factory = item.Type switch
            {
                "bread" => new BreadFactory(),
                "milk" => new MilkFactory(),
                "tshirt" => new TShirtFactory(),
                "jacket" => new JacketFactory(),
                "smartphone" => new SmartphoneFactory(),
                "laptop" => new LaptopFactory(),
                _ => throw new InvalidOperationException($"Unsupported product type '{item.Type}'.")
            };

            facade.AddProduct(factory.CreateProduct(new CreateProductDto
            {
                Name = item.Name,
                Price = Price.Create(item.Price),
                Quantity = Quantity.Create(item.Quantity),
                Weight = Weight.Create(item.Weight, WeightMeasure.Kilogram)
            }));
        }
    }
}

public sealed class B2BRules : IBusinessRules
{
    public decimal TargetTurnover { get; init; } = 500_000m;
    public decimal StartingBudget { get; init; } = 2_000_000m;
    public int TurnLimit { get; init; } = 500;
    public int MaxOrdersPerTurn => 2;

    public void Setup(IShopSimulation system)
    {
        ArgumentNullException.ThrowIfNull(system);
        B2CRules.AddProducts(system.Facade, [
            ("laptop", "Wholesale laptops", 50_000m, 20, 2m),
            ("smartphone", "Wholesale phones", 25_000m, 40, 0.3m),
            ("jacket", "Wholesale jackets", 10_000m, 30, 1.2m),
            ("tshirt", "Wholesale shirts", 2_500m, 100, 0.25m)
        ]);
        system.SetStartingBudget(StartingBudget);
        system.SetTurnLimit(TurnLimit);
    }

    public bool CheckVictory(IShopSimulation system) => system.Turnover >= TargetTurnover;

    public bool CheckDefeat(IShopSimulation system) =>
        system.TurnNumber > TurnLimit || system.RemainingBudget <= 0m;

    public int GetMaxOrdersPerTurn() => MaxOrdersPerTurn;
    public decimal GetStartingBudget() => StartingBudget;

    public IDelivery CreateDelivery(string region = "Default") => new PostDelivery(region);
}
