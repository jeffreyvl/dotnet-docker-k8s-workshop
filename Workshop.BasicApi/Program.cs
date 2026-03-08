var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.MapGet("/whoami", () => Results.Ok(new
{
    MachineName = Environment.MachineName,
    Timestamp   = DateTime.UtcNow
}));

app.Run();
