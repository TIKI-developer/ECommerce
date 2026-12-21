using ECommerce.Application.Integration;
using ECommerce.Core.Parsing;

namespace ECommerce.Application.Integration.Input;

public sealed class SimulationInputHandler : ShopInputHandler
{
    protected override bool CanHandle(CommandLine request) =>
        request.Verb.Equals("start_simulation", StringComparison.OrdinalIgnoreCase) ||
        request.Verb.Equals("next_turn", StringComparison.OrdinalIgnoreCase) ||
        request.Verb.Equals("end_simulation", StringComparison.OrdinalIgnoreCase);

    protected override IShopCommand Process(CommandLine request)
    {
        if (request.Tokens.Count != 1)
        {
            throw Invalid(request, "start_simulation | next_turn | end_simulation");
        }

        return new SimulationControlCommand(request.Verb.ToLowerInvariant());
    }
}
