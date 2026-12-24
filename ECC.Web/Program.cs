using ECC.Core;
using ECC.Data;
using ECC.Web.Components;
using NLog;
using NLog.Web;

var logger = NLog.LogManager.Setup().LoadConfigurationFromAppSettings().GetCurrentClassLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    // Add services to the container.
    builder.Services.AddRazorComponents()
        .AddInteractiveServerComponents();

    // NLog: Setup NLog for Dependency injection
    builder.Logging.ClearProviders();
    builder.Host.UseNLog();

    builder.Services.AddSingleton<NLog.ILogger>(logger);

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
        logger.Error($"Database file {databaseFileName} not found in folder {storageFolder}");
        return;
    }

    var sqliteStorage = new SQLiteStorageManager(storageFolder, databaseFileName);
    IChecklistManager checklistManager = new ChecklistSqlManager(sqliteStorage);
    builder.Services.AddSingleton<IChecklistManager>(checklistManager);

    var app = builder.Build();

    // Configure the HTTP request pipeline.
    if (!app.Environment.IsDevelopment())
    {
        app.UseExceptionHandler("/Error", createScopeForErrors: true);
        app.UseHsts();
    }

    app.UseHttpsRedirection();

    app.UseStaticFiles();
    app.UseAntiforgery();

    app.MapRazorComponents<App>()
        .AddInteractiveServerRenderMode();

    app.Run();

    logger.Debug("init complete");
}
catch (Exception exception)
{
    // NLog: catch setup errors
    logger.Error(exception, "Stopped program because of exception");
    throw;
}
finally
{
    // Ensure to flush and stop internal timers/threads before application-exit (Avoid segmentation fault on Linux)
    NLog.LogManager.Shutdown();
}
