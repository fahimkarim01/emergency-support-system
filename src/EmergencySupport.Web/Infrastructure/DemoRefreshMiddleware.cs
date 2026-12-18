using EmergencySupport.Web.Services;

namespace EmergencySupport.Web.Infrastructure;

public class DemoRefreshMiddleware(RequestDelegate next, ILogger<DemoRefreshMiddleware> log)
{
    private static long lastCheck = Environment.TickCount64 - CheckIntervalMs;
    private const long CheckIntervalMs = 60_000;

    public async Task InvokeAsync(HttpContext ctx, DemoService demo)
    {
        if (demo.Enabled && HttpMethods.IsGet(ctx.Request.Method) && !Path.HasExtension(ctx.Request.Path.Value))
        {
            var now = Environment.TickCount64;
            var seen = Interlocked.Read(ref lastCheck);
            if (now - seen >= CheckIntervalMs && Interlocked.CompareExchange(ref lastCheck, now, seen) == seen)
            {
                try { await demo.ResetIfStaleAsync(); }
                catch (Exception ex) { log.LogWarning(ex, "Demo refresh check failed."); }
            }
        }
        await next(ctx);
    }
}
