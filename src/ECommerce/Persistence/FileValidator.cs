using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace ECommerce.Persistence;

public static class FileValidator
{
    public const string Signature = "SHOP_SAVE_V1";
    public const int CurrentVersion = 1;
    internal static readonly UTF8Encoding Utf8 = new(false, true);

    public static bool Validate(string filename)
    {
        try
        {
            _ = ReadAndValidate(filename);
            return true;
        }
        catch (Exception exception) when (exception is ArgumentException or FormatException or JsonException or
            IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    internal static ValidatedSave ReadAndValidate(string filename)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filename);
        using var stream = new FileStream(filename, FileMode.Open, FileAccess.Read, FileShare.Read);
        using var reader = new StreamReader(stream, Utf8, detectEncodingFromByteOrderMarks: false);
        return ValidateText(reader.ReadToEnd());
    }

    internal static ValidatedSave ValidateText(string contents)
    {
        ArgumentNullException.ThrowIfNull(contents);
        var firstLineEnd = contents.IndexOf('\n');
        var secondLineEnd = firstLineEnd < 0 ? -1 : contents.IndexOf('\n', firstLineEnd + 1);
        var thirdLineEnd = secondLineEnd < 0 ? -1 : contents.IndexOf('\n', secondLineEnd + 1);
        if (firstLineEnd < 0 || secondLineEnd < 0 || thirdLineEnd < 0 ||
            !string.Equals(contents[..firstLineEnd].TrimEnd('\r'), Signature, StringComparison.Ordinal))
        {
            throw new ArgumentException("Сигнатура или структура файла сохранения неверна.");
        }

        var versionText = contents[(firstLineEnd + 1)..secondLineEnd].TrimEnd('\r');
        if (!int.TryParse(versionText, NumberStyles.None, CultureInfo.InvariantCulture, out var version) ||
            version != CurrentVersion)
        {
            throw new ArgumentException("Версия файла сохранения не поддерживается.");
        }

        var checksumLine = contents[(secondLineEnd + 1)..thirdLineEnd].TrimEnd('\r');
        const string checksumPrefix = "SHA256=";
        if (!checksumLine.StartsWith(checksumPrefix, StringComparison.Ordinal))
        {
            throw new ArgumentException("В файле отсутствует контрольная сумма SHA-256.");
        }

        byte[] expectedChecksum;
        try
        {
            expectedChecksum = Convert.FromHexString(checksumLine[checksumPrefix.Length..]);
        }
        catch (FormatException exception)
        {
            throw new ArgumentException("Контрольная сумма в файле имеет неверный формат.", exception);
        }

        if (expectedChecksum.Length != SHA256.HashSizeInBytes)
        {
            throw new ArgumentException("Длина контрольной суммы файла неверна.");
        }

        var payload = contents[(thirdLineEnd + 1)..];
        if (payload.Length == 0)
        {
            throw new ArgumentException("В файле отсутствует JSON-снимок.");
        }

        var actualChecksum = SHA256.HashData(Utf8.GetBytes(payload));
        if (!CryptographicOperations.FixedTimeEquals(expectedChecksum, actualChecksum))
        {
            throw new ArgumentException("Контрольная сумма файла сохранения не совпадает.");
        }

        ValidatePayloadStructure(payload, version);
        return new ValidatedSave(payload, Convert.ToHexString(actualChecksum));
    }

    private static void ValidatePayloadStructure(string payload, int headerVersion)
    {
        using var document = JsonDocument.Parse(payload);
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object ||
            !root.TryGetProperty(nameof(ShopSnapshotPayload.Version), out var version) ||
            version.ValueKind != JsonValueKind.Number || !version.TryGetInt32(out var payloadVersion) ||
            payloadVersion != headerVersion ||
            !IsArray(root, nameof(ShopSnapshotPayload.ProductsData)) ||
            !IsArray(root, nameof(ShopSnapshotPayload.WarehouseStock)) ||
            !IsArray(root, nameof(ShopSnapshotPayload.OrdersData)) ||
            !IsArray(root, nameof(ShopSnapshotPayload.ActiveDiscounts)) ||
            !IsArray(root, nameof(ShopSnapshotPayload.ReservationsData)) ||
            !root.TryGetProperty(nameof(ShopSnapshotPayload.OrderAccounting), out var accounting) ||
            accounting.ValueKind != JsonValueKind.Object ||
            !IsNumber(accounting, nameof(OrderAccountingData.Turnover)) ||
            !IsObject(accounting, nameof(OrderAccountingData.CustomerBonuses)) ||
            !IsObject(accounting, nameof(OrderAccountingData.PaidAmounts)) ||
            !IsObject(accounting, nameof(OrderAccountingData.PaidCashbacks)) ||
            !root.TryGetProperty(nameof(ShopSnapshotPayload.ProductIdCounter), out var productCounter) ||
            productCounter.ValueKind != JsonValueKind.Number || !productCounter.TryGetInt32(out _) ||
            !root.TryGetProperty(nameof(ShopSnapshotPayload.OrderIdCounter), out var orderCounter) ||
            orderCounter.ValueKind != JsonValueKind.Number || !orderCounter.TryGetInt32(out _) ||
            !root.TryGetProperty(nameof(ShopSnapshotPayload.ShopSettings), out var settings) ||
            settings.ValueKind != JsonValueKind.Object ||
            !IsNumber(settings, nameof(ShopSettingsData.MaxActiveOrders)) ||
            !IsNumber(settings, nameof(ShopSettingsData.WarehouseLoadLimit)) ||
            !IsObject(settings, nameof(ShopSettingsData.WarehouseCapacities)))
        {
            throw new ArgumentException("JSON-снимок имеет неверную структуру или версию.");
        }
    }

    private static bool IsArray(JsonElement root, string propertyName) =>
        root.TryGetProperty(propertyName, out var property) && property.ValueKind == JsonValueKind.Array;

    private static bool IsObject(JsonElement root, string propertyName) =>
        root.TryGetProperty(propertyName, out var property) && property.ValueKind == JsonValueKind.Object;

    private static bool IsNumber(JsonElement root, string propertyName) =>
        root.TryGetProperty(propertyName, out var property) && property.ValueKind == JsonValueKind.Number;

    internal sealed record ValidatedSave(string Payload, string Checksum);
}
