using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using ECommerce.Application;

namespace ECommerce.Persistence;

public static class ShopSaver
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.General);

    public static void Save(ShopFacade shop, string filename)
    {
        ArgumentNullException.ThrowIfNull(shop);
        ArgumentException.ThrowIfNullOrWhiteSpace(filename);

        var memento = shop.CreateMemento();
        var payload = JsonSerializer.Serialize(memento.CopyPayload(), JsonOptions);
        var checksum = Convert.ToHexString(SHA256.HashData(FileValidator.Utf8.GetBytes(payload)));
        if (!string.Equals(checksum, memento.Checksum, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Контрольная сумма снимка изменилась перед записью.");
        }

        var fullPath = Path.GetFullPath(filename);
        var directory = Path.GetDirectoryName(fullPath)
            ?? throw new ArgumentException("Не удалось определить каталог файла сохранения.", nameof(filename));
        Directory.CreateDirectory(directory);
        var temporaryPath = Path.Combine(directory, $".{Path.GetFileName(fullPath)}.{Guid.NewGuid():N}.tmp");

        try
        {
            using (var stream = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            using (var writer = new StreamWriter(stream, FileValidator.Utf8))
            {
                writer.NewLine = "\n";
                writer.WriteLine(FileValidator.Signature);
                writer.WriteLine(FileValidator.CurrentVersion.ToString(CultureInfo.InvariantCulture));
                writer.WriteLine($"SHA256={checksum}");
                writer.Write(payload);
            }

            File.Move(temporaryPath, fullPath, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }
        }
    }
}
