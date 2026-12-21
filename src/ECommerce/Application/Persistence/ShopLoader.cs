using System.Text.Json;

namespace ECommerce.Application.Persistence;

public static class ShopLoader
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.General);

    public static ShopMemento Load(string filename)
    {
        try
        {
            var validated = FileValidator.ReadAndValidate(filename);
            var payload = JsonSerializer.Deserialize<ShopSnapshotPayload>(validated.Payload, JsonOptions)
                ?? throw new ArgumentException("Не удалось прочитать снимок магазина.", nameof(filename));
            return new ShopMemento(payload, validated.Checksum);
        }
        catch (JsonException exception)
        {
            throw new ArgumentException("JSON файла сохранения некорректен.", nameof(filename), exception);
        }
    }
}
