namespace ECommerce.Core.Errors;

public sealed class UnhandledRequestException : InputException
{
    public UnhandledRequestException(object request)
        : base($"Запрос не обработан: {request}.") { }
}
