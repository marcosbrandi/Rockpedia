namespace Rockpedia.Application.Common;
public interface ICursorProtector
{
    string Protect(string purpose, string payload);
    bool TryUnprotect(string purpose, string token, out string payload);
}
