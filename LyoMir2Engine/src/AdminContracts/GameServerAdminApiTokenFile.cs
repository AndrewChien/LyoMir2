using System.Security.Cryptography;
using System.Text;

namespace AdminContracts;

public static class GameServerAdminApiTokenFile
{
    public const string TokenFileName = "admin-api-token.txt";

    public static string ResolveBuildRootTokenFilePath(string buildRoot)
    {
        if (string.IsNullOrWhiteSpace(buildRoot))
        {
            throw new ArgumentException("BuildRoot 不能为空。", nameof(buildRoot));
        }

        return Path.GetFullPath(Path.Combine(buildRoot, "Mir200", TokenFileName));
    }

    public static string ResolveBuildRootDatabaseTokenFilePath(string buildRoot)
    {
        if (string.IsNullOrWhiteSpace(buildRoot))
        {
            throw new ArgumentException("BuildRoot 不能为空。", nameof(buildRoot));
        }

        return Path.GetFullPath(Path.Combine(buildRoot, "DBServer", TokenFileName));
    }

    public static string ResolveDirectoryTokenFilePath(string serviceDirectory)
    {
        if (string.IsNullOrWhiteSpace(serviceDirectory))
        {
            throw new ArgumentException("服务目录不能为空。", nameof(serviceDirectory));
        }

        return Path.GetFullPath(Path.Combine(serviceDirectory, TokenFileName));
    }

    public static string ResolveToken(string? explicitToken, string? tokenFilePath)
    {
        var normalizedToken = NormalizeToken(explicitToken);
        if (!string.IsNullOrWhiteSpace(normalizedToken))
        {
            if (!string.IsNullOrWhiteSpace(tokenFilePath))
            {
                WriteToken(tokenFilePath, normalizedToken);
            }

            return normalizedToken;
        }

        if (string.IsNullOrWhiteSpace(tokenFilePath))
        {
            return string.Empty;
        }

        return ReadOrCreateToken(tokenFilePath);
    }

    public static string ReadOrCreateToken(string tokenFilePath)
    {
        var fullPath = NormalizeTokenFilePath(tokenFilePath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath) ?? ".");

        for (var attempt = 0; attempt < 20; attempt++)
        {
            try
            {
                return ReadOrCreateTokenCore(fullPath);
            }
            catch (IOException) when (attempt < 19)
            {
                Thread.Sleep(50);
            }
        }

        return ReadOrCreateTokenCore(fullPath);
    }

    public static void WriteToken(string tokenFilePath, string token)
    {
        var fullPath = NormalizeTokenFilePath(tokenFilePath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath) ?? ".");
        File.WriteAllText(fullPath, NormalizeToken(token) ?? string.Empty, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    }

    public static string GenerateToken()
    {
        return Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant();
    }

    private static string ReadOrCreateTokenCore(string fullPath)
    {
        using var stream = new FileStream(fullPath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: true);
        var existing = NormalizeToken(reader.ReadToEnd());
        if (!string.IsNullOrWhiteSpace(existing))
        {
            return existing;
        }

        var token = GenerateToken();
        stream.SetLength(0);
        stream.Position = 0;
        using var writer = new StreamWriter(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false), leaveOpen: true);
        writer.Write(token);
        writer.Flush();
        stream.Flush(true);
        return token;
    }

    private static string NormalizeTokenFilePath(string tokenFilePath)
    {
        return Path.GetFullPath(tokenFilePath);
    }

    private static string? NormalizeToken(string? token)
    {
        var normalized = (token ?? string.Empty).Trim();
        return string.IsNullOrWhiteSpace(normalized) ? null : normalized;
    }
}
