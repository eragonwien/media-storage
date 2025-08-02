namespace MediaStorage.Shared;

using System.Security.Cryptography;

public static class Extensions
{
    public static async Task<string> ComputeHashAsync(this Stream stream, CancellationToken cancellationToken = default)
    {
        using var sha256 = SHA256.Create();
        var hashBytes = await sha256.ComputeHashAsync(stream, cancellationToken);
        stream.Seek(0, SeekOrigin.Begin);

        return BitConverter.ToString(hashBytes).ToStandardHashString();
    }

    public static string ToStandardHashString(this string hash) => hash.Replace("-", string.Empty).ToLower(System.Globalization.CultureInfo.InvariantCulture);
}
