using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;

namespace Rockpedia.Api.Tests;

public sealed class CursorProtectionTests
{
    [Fact]
    public void DataProtectionKeyRing_AllowsUnprotectAfterProviderRestart()
    {
        var keyPath = Path.Combine(Path.GetTempPath(), $"rockpedia-dp-{Guid.NewGuid():N}");
        const string applicationName = "RockPedia.CursorProtection.Tests";
        const string purpose = "community-admin-queue-v1";
        const string payload = "v1|comments|actor|context|638000000000000000|00000000-0000-0000-0000-000000000001";

        try
        {
            string token;
            using (var firstProvider = CreateProvider(keyPath, applicationName))
            {
                token = firstProvider.GetRequiredService<IDataProtectionProvider>()
                    .CreateProtector(purpose)
                    .Protect(payload);
            }

            // A fresh service provider simulates an API process restart. It
            // must read the same persisted key ring to continue accepting cursors.
            using (var restartedProvider = CreateProvider(keyPath, applicationName))
            {
                var restored = restartedProvider.GetRequiredService<IDataProtectionProvider>()
                    .CreateProtector(purpose)
                    .Unprotect(token);
                Assert.Equal(payload, restored);
            }

            using var isolatedProvider = CreateProvider(keyPath, applicationName + ".Other");
            Assert.Throws<CryptographicException>(() =>
                isolatedProvider.GetRequiredService<IDataProtectionProvider>()
                    .CreateProtector(purpose)
                    .Unprotect(token));
        }
        finally
        {
            if (Directory.Exists(keyPath))
                Directory.Delete(keyPath, recursive: true);
        }
    }

    private static ServiceProvider CreateProvider(string keyPath, string applicationName)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDataProtection()
            .SetApplicationName(applicationName)
            .PersistKeysToFileSystem(new DirectoryInfo(keyPath));
        return services.BuildServiceProvider();
    }
}
