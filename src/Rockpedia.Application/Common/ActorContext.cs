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
    bool IsAdmin,
    Guid? LocalUserId = null)
{
    public static ActorContext Admin(
        string actorId, Guid correlationId, Guid? localUserId = null) =>
        new(AuditActorType.Admin, actorId, correlationId, IsAdmin: true, localUserId);

    /// <summary>A logged-in regular user. Identity is server-derived; the
    /// local user id anchors ratings, collection items and comments.</summary>
    public static ActorContext User(
        Guid localUserId, string actorId, Guid correlationId) =>
        new(AuditActorType.HumanUser, actorId, correlationId,
            IsAdmin: false, localUserId);

    public static ActorContext Visitor(Guid correlationId) =>
        new(AuditActorType.HumanUser, "visitor", correlationId, IsAdmin: false);
}
