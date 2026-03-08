var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

// Dedicated health probe endpoint — always returns 200 OK.
// Used by Kubernetes liveness and readiness probes so that probe failures
// reflect the app's own availability, not the presence of a specific secret.
app.MapGet("/healthz", () => Results.Ok());

app.MapGet("/secret", (IConfiguration config) =>
{
    var token = config["VAULT_TOKEN"]
        ?? Environment.GetEnvironmentVariable("VAULT_TOKEN");

    return string.IsNullOrWhiteSpace(token)
        ? Results.Problem(
            detail:     "The VAULT_TOKEN environment variable is not set.",
            title:      "Secret not found.",
            statusCode: 500)
        : Results.Ok(new
        {
            Message     = "Secret successfully retrieved.",
            VaultToken  = token,
            MachineName = Environment.MachineName,
            Timestamp   = DateTime.UtcNow
        });
});

app.Run();
