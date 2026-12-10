using System.Text.Json;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace HomeBudget.Infrastructure.Security.Pqc;

/// <summary>
/// Development key store: generates master keys on first use and keeps them in a local JSON file.
/// Never use in production — private keys are stored unprotected.
/// </summary>
internal sealed partial class FileSystemPqcKeyStore(
    IOptions<PqcOptions> options,
    IHostEnvironment environment,
    ILogger<FileSystemPqcKeyStore> logger) : IPqcKeyStore
{
    private const string FileName = "pqc-master-keys.json";
    private static readonly Lock Gate = new();

    public PqcKeySet Load()
    {
        if (environment.IsProduction())
        {
            throw new InvalidOperationException("File-system PQC key store must not be used in production.");
        }

        var directory = Path.GetFullPath(options.Value.KeyDirectory, environment.ContentRootPath);
        var path = Path.Combine(directory, FileName);

        lock (Gate)
        {
            if (File.Exists(path))
            {
                var material = JsonSerializer.Deserialize<PqcKeyMaterial>(File.ReadAllText(path))
                    ?? throw new InvalidOperationException($"Key file '{path}' is empty.");
                return PqcKeyFactory.Import(material);
            }

            Directory.CreateDirectory(directory);
            var keys = PqcKeyFactory.Generate();
            File.WriteAllText(path, JsonSerializer.Serialize(PqcKeyFactory.Export(keys)));
            LogGenerated(logger, path);
            return keys;
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Generated new development PQC master keys at {Path}. Do not commit this file.")]
    private static partial void LogGenerated(ILogger logger, string path);
}
