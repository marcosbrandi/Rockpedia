using System.Text;
using Rockpedia.Application.Common;
namespace Rockpedia.Application.Tests;
internal sealed class TestCursorProtector : ICursorProtector
{
    public string Protect(string purpose, string payload) =>
        Convert.ToBase64String(Encoding.UTF8.GetBytes(purpose + "\n" + payload));
    public bool TryUnprotect(string purpose, string token, out string payload)
    {
        payload = string.Empty;
        try
        {
            var parts = Encoding.UTF8.GetString(Convert.FromBase64String(token)).Split('\n', 2);
            if (parts.Length != 2 || parts[0] != purpose) return false;
            payload = parts[1];
            return true;
        }
        catch (FormatException) { return false; }
    }
}
