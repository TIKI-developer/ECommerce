using System.Security.Cryptography;
using System.Text.Json;

namespace ECommerce.Persistence;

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
            var canonicalJson = JsonSerializer.Serialize(payload, JsonOptions);
            var checksum = Convert.ToHexString(SHA256.HashData(FileValidator.Utf8.GetBytes(canonicalJson)));
            return new ShopMemento(payload, checksum);
        }
        catch (JsonException exception)
        {
            throw new ArgumentException("JSON файла сохранения некорректен.", nameof(filename), exception);
        }
    }
}
