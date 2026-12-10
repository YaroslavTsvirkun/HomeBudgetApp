using System.Security.Cryptography;
using HomeBudget.Infrastructure.Persistence;
using HomeBudget.Infrastructure.Security.Pqc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace HomeBudget.Infrastructure.Security.KeyManagement;

/// <summary>
/// On start-up: loads all data keys, verifies their SLH-DSA attestation, unwraps them with ML-KEM
/// and fills the <see cref="DataKeyRing"/>. Creates the first data key if none exists.
/// </summary>
internal sealed partial class DataKeyRingInitializer(
    IServiceScopeFactory scopeFactory,
    DataKeyRing keyRing,
    IKeyEncapsulation kem,
    IKeyAttestationSigner attestationSigner,
    TimeProvider timeProvider,
    ILogger<DataKeyRingInitializer> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HomeBudgetDbContext>();

        var records = await db.DataEncryptionKeys.AsNoTracking().ToListAsync(cancellationToken);
        if (!records.Exists(k => k.IsActive))
        {
            records.Add(await CreateActiveKeyAsync(db, cancellationToken));
        }

        var keys = records
            .Where(r => r.MasterKeyFingerprint.AsSpan().SequenceEqual(kem.PublicKeyFingerprint))
            .Select(Unwrap)
            .ToList();

        var active = records.Single(r => r.IsActive);
        keyRing.Load(keys, active.Id);
        LogLoaded(logger, keys.Count, active.Id);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private async Task<DataEncryptionKey> CreateActiveKeyAsync(HomeBudgetDbContext db, CancellationToken cancellationToken)
    {
        var encapsulated = kem.Encapsulate();
        CryptographicOperations.ZeroMemory(encapsulated.Secret);

        var record = DataEncryptionKey.Create(kem.Algorithm, encapsulated.Encapsulation, kem.PublicKeyFingerprint, timeProvider.GetUtcNow());
        record.Attest(attestationSigner.Sign(record.GetAttestationPayload()), attestationSigner.Algorithm);

        db.DataEncryptionKeys.Add(record);
        await db.SaveChangesAsync(cancellationToken);
        LogCreated(logger, record.Id);
        return record;
    }

    private DataKey Unwrap(DataEncryptionKey record)
    {
        if (!attestationSigner.Verify(record.GetAttestationPayload(), record.Attestation))
        {
            throw new CryptographicException($"Attestation of data key {record.Id} is invalid — key table may have been tampered with.");
        }

        var secret = kem.Decapsulate(record.Encapsulation);
        try
        {
            return new DataKey(record.Id, DataKeyDerivation.DeriveDataKey(secret, record.Id));
        }
        finally
        {
            CryptographicOperations.ZeroMemory(secret);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Created new data encryption key {KeyId} (ML-KEM-768 wrapped, SLH-DSA attested).")]
    private static partial void LogCreated(ILogger logger, Guid keyId);

    [LoggerMessage(Level = LogLevel.Information, Message = "Loaded {Count} data encryption key(s); active key {KeyId}.")]
    private static partial void LogLoaded(ILogger logger, int count, Guid keyId);
}
