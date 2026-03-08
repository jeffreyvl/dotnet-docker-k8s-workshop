using Microsoft.Data.SqlClient;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

// Ensure the WorkshopDb database and Products table exist on startup
var connectionString = builder.Configuration.GetConnectionString("SqlServer")
    ?? Environment.GetEnvironmentVariable("SQLSERVER_CONNECTION_STRING");

if (!string.IsNullOrWhiteSpace(connectionString))
{
    // Connect to master to create the database if it doesn't exist
    var masterConnectionString = new SqlConnectionStringBuilder(connectionString)
    {
        InitialCatalog = "master"
    }.ConnectionString;

    // Retry loop — SQL Server takes a few seconds to be ready in Docker
    for (int attempt = 1; attempt <= 10; attempt++)
    {
        try
        {
            await using var connection = new SqlConnection(masterConnectionString);
            await connection.OpenAsync();

            await using var cmd = connection.CreateCommand();

            cmd.CommandText = """
                IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = 'WorkshopDb')
                    CREATE DATABASE WorkshopDb;
                """;
            await cmd.ExecuteNonQueryAsync();

            cmd.CommandText = """
                USE WorkshopDb;
                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Products')
                    CREATE TABLE Products (
                        Id       INT IDENTITY PRIMARY KEY,
                        Name     NVARCHAR(100) NOT NULL,
                        Price    DECIMAL(18,2) NOT NULL,
                        Created  DATETIME2     NOT NULL DEFAULT GETUTCDATE()
                    );
                """;
            await cmd.ExecuteNonQueryAsync();

            app.Logger.LogInformation("Database and tables are ready.");
            break;
        }
        catch (Exception ex)
        {
            app.Logger.LogWarning("Attempt {Attempt}/10 — DB not ready yet: {Message}", attempt, ex.Message);
            if (attempt == 10) throw;
            await Task.Delay(TimeSpan.FromSeconds(5));
        }
    }
}

app.MapGet("/status", async () =>
{
    if (string.IsNullOrWhiteSpace(connectionString))
        return Results.Problem("Connection string is not configured.", statusCode: 500);

    try
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();

        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT @@VERSION;";
        var version = await command.ExecuteScalarAsync();

        return Results.Ok(new
        {
            Status        = "Connected",
            Database      = connection.Database,
            ServerVersion = version?.ToString(),
            Timestamp     = DateTime.UtcNow
        });
    }
    catch (Exception ex)
    {
        return Results.Problem(
            detail:     ex.Message,
            title:      "Database connection failed.",
            statusCode: 503);
    }
});

app.Run();
