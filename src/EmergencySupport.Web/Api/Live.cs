using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace EmergencySupport.Web.Api;

[Authorize]
public class LiveHub : Hub;

public class LiveSignal(IHubContext<LiveHub> hub)
{
    public Task ChangedAsync() => hub.Clients.All.SendAsync("changed");
}
