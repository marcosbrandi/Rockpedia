using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using Rockpedia.Application.Common;
namespace Rockpedia.Api.Security;
public sealed class DataProtectionCursorProtector(IDataProtectionProvider provider) : ICursorProtector
{
    public string Protect(string purpose, string payload)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(purpose);
        ArgumentNullException.ThrowIfNull(payload);
        return provider.CreateProtector(purpose).Protect(payload);
    }
    public bool TryUnprotect(string purpose, string token, out string payload)
    {
        payload = string.Empty;
        if (string.IsNullOrWhiteSpace(purpose) || string.IsNullOrWhiteSpace(token) || token.Length > 4096) return false;
        try { payload = provider.CreateProtector(purpose).Unprotect(token); return true; }
        catch (CryptographicException) { return false; }
        catch (ArgumentException) { return false; }
    }
}
