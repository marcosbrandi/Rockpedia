using Rockpedia.Domain.Auditing;

namespace Rockpedia.Application.Common;

/// <summary>
/// Who is performing a use case. Supplied explicitly by the caller: when
/// Auth-Gateway integration lands, the BFF derives this from the
/// authenticated local user. There is no hidden system actor and no
/// parallel local login.
/// </summary>
public sealed record ActorContext(
    AuditActorType ActorType,
    string ActorId,
    Guid CorrelationId,
    bool IsAdmin)
{
    public static ActorContext Admin(string actorId, Guid correlationId) =>
        new(AuditActorType.Admin, actorId, correlationId, IsAdmin: true);

    public static ActorContext Visitor(Guid correlationId) =>
        new(AuditActorType.HumanUser, "visitor", correlationId, IsAdmin: false);
}
