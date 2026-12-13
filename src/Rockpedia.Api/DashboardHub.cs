using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Rockpedia.Api;

/// <summary>
/// Live-dashboard hub at <c>/hubs/dashboard</c>. Anonymous and read-only
/// by construction: it declares no client-callable methods, so connected
/// clients cannot mutate anything through it. The server broadcasts the
/// <see cref="DashboardChangeBroadcaster.ChangedEventName"/> event with
/// only a UTC timestamp payload — never catalog, community or audit
/// data — and clients refetch the public dashboard aggregation through
/// the existing read endpoints, which keep enforcing Published-only
/// visibility. Anonymous access matches the public dashboard read; no
/// per-user data crosses this channel.
/// </summary>
[AllowAnonymous]
public sealed class DashboardHub : Hub
{
}
