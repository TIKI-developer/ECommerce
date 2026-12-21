using ECommerce.Application.DeliveryContext;
using ECommerce.Application.Integration;
using ECommerce.Application.Integration.Input;
using ECommerce.Application.OrderContext;
using ECommerce.Application.WarehouseContext;
using ECommerce.Core.Chain;
using ECommerce.Core.Interfaces;
using ECommerce.Core.Logging;

namespace ECommerce.Application.Simulation;

public sealed class ShopSystem<TRules> : IShopSimulation
    where TRules : IBusinessRules
{
    private static readonly object InstanceLock = new();
    private static ShopSystem<TRules>? _instance;

    private readonly TRules _businessRules;
    private readonly int _participantCount;
    private readonly decimal[] _operatorTurnovers;
    private readonly int[] _operatorOrders;
    private readonly int _maxActionsPerTurn;
    private int _currentOperator;
    private int _actionsRemaining;
    private bool _isStarted;
    private bool _isActive;
    private bool _isVictory;
    private bool _isDefeat;
    private decimal _remainingBudget;
    private int _turnLimit = int.MaxValue;

    public ShopFacade Facade { get; }
    public int ParticipantCount => _participantCount;
    public int TurnNumber { get; private set; } = 1;
    public int CurrentOperator => _currentOperator + 1;
    public int ActionsRemaining => _actionsRemaining;
    public bool IsActive => _isActive;
    public decimal RemainingBudget => _remainingBudget;
    public decimal Turnover => Facade.Orders.Turnover;
    public int CompletedOrderCount => Facade.Orders.Orders.Count(order => order.Status != OrderStatus.Cancelled);
    public bool Victory => _isVictory;
    public bool Defeat => _isDefeat;

    private ShopSystem(TRules businessRules, int participantCount, ShopFacade? facade)
    {
        ArgumentNullException.ThrowIfNull(businessRules);
        if (participantCount is not (1 or 2))
        {
            throw new ArgumentOutOfRangeException(nameof(participantCount), "Поддерживается один или два оператора.");
        }

        var maxActions = businessRules.GetMaxOrdersPerTurn();
        if (maxActions <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(businessRules), "Лимит действий за ход должен быть положительным.");
        }

        var startingBudget = businessRules.GetStartingBudget();
        if (startingBudget < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(businessRules), "Начальный бюджет не может быть отрицательным.");
        }

        _businessRules = businessRules;
        _participantCount = participantCount;
        _maxActionsPerTurn = maxActions;
        _actionsRemaining = maxActions;
        _operatorTurnovers = new decimal[participantCount];
        _operatorOrders = new int[participantCount];
        _remainingBudget = startingBudget;
        Facade = facade ?? new ShopFacade(
            Warehouse.Create([], 500, new NullLogger()),
            OrderManager.Create(500, new NullLogger()),
            new NullLogger());
    }

    public static ShopSystem<TRules> GetInstance(TRules rules, int participantCount = 1, ShopFacade? facade = null)
    {
        ArgumentNullException.ThrowIfNull(rules);
        lock (InstanceLock)
        {
            if (_instance is not null)
            {
                if (!ReferenceEquals(_instance._businessRules, rules) ||
                    _instance._participantCount != participantCount ||
                    (facade is not null && !ReferenceEquals(_instance.Facade, facade)))
                {
                    throw new InvalidOperationException(
                        "Сессия уже создана с другой конфигурацией. Вызовите ResetSession для явного перезапуска.");
                }

                return _instance;
            }

            _instance = new ShopSystem<TRules>(rules, participantCount, facade);
            return _instance;
        }
    }

    public static ShopSystem<TRules> ResetSession(TRules rules, int participantCount = 1, ShopFacade? facade = null)
    {
        ArgumentNullException.ThrowIfNull(rules);
        lock (InstanceLock)
        {
            _instance = new ShopSystem<TRules>(rules, participantCount, facade);
            return _instance;
        }
    }

    public void Run()
    {
        if (_isStarted)
        {
            if (_isActive) return;
            throw new InvalidOperationException("Симуляция уже завершена. Для новой сессии вызовите ResetSession.");
        }

        if (Facade.Warehouse.Count != 0)
        {
            throw new InvalidOperationException("Для запуска режима используйте пустой склад или создайте новую ShopFacade.");
        }

        _businessRules.Setup(this);
        _isStarted = true;
        _isActive = true;
        CheckOutcome();
    }

    public void NextTurn()
    {
        EnsureActive();
        AdvanceOperator();
    }

    public string ProcessAction(string action)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(action);
        var normalized = action.Trim();
        var commandText = NormalizeAction(normalized);
        var parser = new ShopCommandParser(HandlerChain.Build(
            new SimulationInputHandler(),
            new LoggingInputHandler(),
            new ProductInputHandler(),
            new OrderInputHandler(),
            new PersistenceInputHandler(),
            new InformationInputHandler()));
        var command = parser.Parse(commandText);
        if (command is SimulationControlCommand control)
        {
            switch (control.Operation)
            {
                case "start_simulation":
                    Run();
                    return "Симуляция запущена.";
                case "next_turn":
                    NextTurn();
                    return $"Ход передан оператору {CurrentOperator}.";
                case "end_simulation":
                    EnsureActive();
                    _isActive = false;
                    return "Симуляция завершена.";
            }
        }

        EnsureActive();
        if (_actionsRemaining == 0)
        {
            throw new InvalidOperationException("Лимит действий за ход исчерпан; передайте ход следующему оператору.");
        }
        var turnoverBefore = Turnover;
        var orderCountBefore = Facade.Orders.Orders.Count;
        var payableOrder = GetOrderForPayment(commandText);
        if (payableOrder is not null && payableOrder.TotalPrice.Value > _remainingBudget)
        {
            throw new InvalidOperationException("Недостаточно бюджета для оплаты заказа.");
        }

        var result = Facade.Execute(command, action);
        var turnoverDelta = Turnover - turnoverBefore;
        if (turnoverDelta > 0m)
        {
            _remainingBudget = Math.Max(0m, _remainingBudget - turnoverDelta);
            _operatorTurnovers[_currentOperator] += turnoverDelta;
        }

        var orderCountDelta = Facade.Orders.Orders.Count - orderCountBefore;
        if (orderCountDelta > 0)
        {
            _operatorOrders[_currentOperator] += orderCountDelta;
        }

        _actionsRemaining--;
        CheckOutcome();
        if (_isActive && _actionsRemaining == 0)
        {
            AdvanceOperator();
        }

        return result;
    }

    public bool IsVictory() => _isVictory;
    public bool IsDefeat() => _isDefeat;
    public int GetCurrentOperator() => CurrentOperator;

    public (int Operator, int Orders, decimal Turnover) GetOperatorScore(int operatorNumber)
    {
        if (operatorNumber < 1 || operatorNumber > _participantCount)
        {
            throw new ArgumentOutOfRangeException(nameof(operatorNumber));
        }

        var index = operatorNumber - 1;
        return (operatorNumber, _operatorOrders[index], _operatorTurnovers[index]);
    }

    public void SetStartingBudget(decimal budget)
    {
        if (budget < 0m) throw new ArgumentOutOfRangeException(nameof(budget));
        _remainingBudget = budget;
    }

    public void SetTurnLimit(int turnLimit)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(turnLimit);
        _turnLimit = turnLimit;
    }

    private static string NormalizeAction(string action)
    {
        if (action.StartsWith("pay ", StringComparison.OrdinalIgnoreCase))
            return $"confirm payment {action[4..].Trim()}";
        if (action.StartsWith("pack ", StringComparison.OrdinalIgnoreCase))
            return $"pack order {action[5..].Trim()}";
        if (action.StartsWith("ship ", StringComparison.OrdinalIgnoreCase))
            return $"ship order {action[5..].Trim()}";
        if (action.StartsWith("deliver ", StringComparison.OrdinalIgnoreCase))
            return $"deliver order {action[8..].Trim()}";
        if (action.StartsWith("cancel ", StringComparison.OrdinalIgnoreCase))
            return $"cancel order {action[7..].Trim()}";
        return action;
    }

    private Order? GetOrderForPayment(string commandText)
    {
        if (!commandText.StartsWith("confirm payment ", StringComparison.OrdinalIgnoreCase)) return null;
        var idText = commandText["confirm payment ".Length..].Trim();
        if (!int.TryParse(idText, out var value)) return null;
        return Facade.Orders.GetOrderById(OrderId.FromValue(value));
    }

    private void CheckOutcome()
    {
        _isVictory = _businessRules.CheckVictory(this);
        _isDefeat = !_isVictory && (_businessRules.CheckDefeat(this) || TurnNumber > _turnLimit);
        if (_isVictory || _isDefeat) _isActive = false;
    }

    private void AdvanceOperator()
    {
        _currentOperator = (_currentOperator + 1) % _participantCount;
        if (_currentOperator == 0) TurnNumber++;
        _actionsRemaining = _maxActionsPerTurn;
        CheckOutcome();
    }

    private void EnsureActive()
    {
        if (!_isStarted) throw new InvalidOperationException("Сначала запустите симуляцию методом Run().");
        if (!_isActive) throw new InvalidOperationException("Симуляция не активна.");
    }
}
