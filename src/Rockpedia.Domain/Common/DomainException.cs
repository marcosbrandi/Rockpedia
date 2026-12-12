namespace Rockpedia.Domain.Common;

/// <summary>Raised when a domain invariant would be violated.</summary>
public sealed class DomainException : Exception
{
    public DomainException(string message)
        : base(message)
    {
    }
}
