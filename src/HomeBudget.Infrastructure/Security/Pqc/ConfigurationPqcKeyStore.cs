using Microsoft.Extensions.Options;

namespace HomeBudget.Infrastructure.Security.Pqc;

internal sealed class ConfigurationPqcKeyStore(IOptions<PqcOptions> options) : IPqcKeyStore
{
    public PqcKeySet Load()
    {
        var o = options.Value;
        return PqcKeyFactory.Import(new PqcKeyMaterial(o.MlKemSeed, o.MlDsaSeed, o.SlhDsaPrivateKey));
    }
}
