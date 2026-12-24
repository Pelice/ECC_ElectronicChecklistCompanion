using ECC.Core;
using CTrue.FsConnect;
using ECC.Data;
using ECC.Web.Components;
using ECC.Web.ErrorHandling;
using ECC.Web.Services;
using MudBlazor.Services;
using Serilog;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .WriteTo.File("logs/ecc-.log", rollingInterval: RollingInterval.Day)
    .CreateLogger();

try
{
    Log.Information("Starting ECC application");

    var builder = WebApplication.CreateBuilder(args);

    // Add services to the container.
    builder.Services.AddRazorComponents()
        .AddInteractiveServerComponents();

    builder.Services.AddMudServices();

    // Centralized error tracking
    builder.Services.AddSingleton<ErrorTracker>();

    // Serilog: use Serilog as the logging provider
    builder.Host.UseSerilog();

    // SQLite storage
    string storageFolder = Path.Combine(builder.Environment.ContentRootPath, "Storage");
    if (builder.Environment.IsDevelopment())
    {
        var parent = Directory.GetParent(builder.Environment.ContentRootPath)?.FullName;
        if (!string.IsNullOrEmpty(parent))
            storageFolder = Path.Combine(parent, "Storage");
    }

    string databaseFileName = "database.db";
    if (!File.Exists(Path.Combine(storageFolder, databaseFileName)))
    {
        Log.Error("Database file {DatabaseFileName} not found in folder {StorageFolder}", databaseFileName, storageFolder);
        return;
    }

    var sqliteStorage = new SQLiteStorageManager(storageFolder, databaseFileName);
    IChecklistManager checklistManager = new ChecklistSqlManager(sqliteStorage);
    builder.Services.AddSingleton<IChecklistManager>(checklistManager);

    // Admin storage for CRUD operations
    var adminStorage = new AdminStorageManager(storageFolder, databaseFileName);
    builder.Services.AddSingleton<IAdminStorageManager>(adminStorage);
    builder.Services.AddSingleton<IChecklistAdminManager, ChecklistAdminManager>();
    builder.Services.AddSingleton<IChecklistImportManager, ChecklistImportManager>();
    builder.Services.AddSingleton<IFsConnect, FsConnect>();
    builder.Services.AddSingleton<ISimConnectReader, SimConnectReader>();
    builder.Services.AddSingleton<SimConnectConnectionStatus>();
    builder.Services.AddSingleton<ISimConnectCatalog, SimConnectCatalog>();
    builder.Services.AddSingleton<ISimConnectAutoMatcher, SimConnectAutoMatcher>();
    builder.Services.AddHostedService<SimConnectConnectionMonitor>();

    var app = builder.Build();

    // Centralized error handling: catch unhandled exceptions and redirect to /error/{id}
    app.UseCentralizedErrorHandling();

    // Configure the HTTP request pipeline.
    if (!app.Environment.IsDevelopment())
    {
        app.UseHsts();
    }

    app.UseHttpsRedirection();

    app.UseStaticFiles();
    app.UseAntiforgery();

    app.MapRazorComponents<App>()
        .AddInteractiveServerRenderMode();

    app.MapGet("/api/checklist-template/{format}", (string format, IChecklistImportManager importManager) =>
    {
        IResult result;
        try
        {
            var isExcel = format.Equals("xlsx", StringComparison.OrdinalIgnoreCase);
            var contentType = isExcel
                ? "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"
                : "text/csv";
            var extension = isExcel ? "xlsx" : "csv";
            result = Results.File(
                importManager.CreateTemplate(format),
                contentType,
                $"checklist-import-template.{extension}");
        }
        catch (ArgumentException ex)
        {
            result = Results.BadRequest(ex.Message);
        }

        return result;
    });

    app.Run();

    Log.Debug("Initialization complete");
}
catch (Exception exception)
{
    Log.Error(exception, "Stopped program because of exception");
    throw;
}
finally
{
    Log.CloseAndFlush();
}
