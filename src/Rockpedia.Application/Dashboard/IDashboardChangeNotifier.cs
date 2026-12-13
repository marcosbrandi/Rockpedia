namespace Rockpedia.Application.Dashboard;

/// <summary>
/// Fire-and-forget signal that committed catalog data changed, so live
/// dashboard clients can refetch. Carries no payload: subscribers learn
/// only that something changed, never what, so no catalog, community or
/// audit detail can leak through the notification channel. The Api host
/// bridges this to the SignalR dashboard hub; hosts without live updates
/// (tests, tooling) use <see cref="NullDashboardChangeNotifier"/>.
/// Implementations must never throw into the write path and must not
/// block the caller.
/// </summary>
public interface IDashboardChangeNotifier
{
    void NotifyDashboardChanged();
}

/// <summary>Default no-op notifier used when no live host is registered.</summary>
public sealed class NullDashboardChangeNotifier : IDashboardChangeNotifier
{
    public static NullDashboardChangeNotifier Instance { get; } = new();

    public void NotifyDashboardChanged()
    {
    }
}
