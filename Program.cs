using CrewPromotion.Worker.Clients;
using CrewPromotion.Worker.Configuration;
using CrewPromotion.Worker.Data;
using CrewPromotion.Worker.Evaluators;
using CrewPromotion.Worker.Services;
using CrewPromotion.Worker.Workers;
using Microsoft.EntityFrameworkCore;
using Serilog;

const string logFolder = @"C:\CrewPromotionLog";
Directory.CreateDirectory(logFolder);

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft.EntityFrameworkCore", Serilog.Events.LogEventLevel.Warning)
    .WriteTo.Console()
    .WriteTo.File(
        path: Path.Combine(logFolder, "promotion-.log"),
        rollingInterval: RollingInterval.Day,
        retainedFileCountLimit: 30,
        outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss} [{Level:u3}] {Message:lj}{NewLine}{Exception}")
    .CreateLogger();

try
{
    Log.Information("Host STARTING");

    var builder = Host.CreateApplicationBuilder(args);
    builder.Services.AddWindowsService(options =>
    {
        options.ServiceName = "CabinCrewPromotionWorker";
    });

    builder.Services.AddSerilog();

    builder.Services.Configure<PromotionOptions>(
        builder.Configuration.GetSection(PromotionOptions.SectionName));

    // Register Multiple DbContexts
    builder.Services.AddDbContext<AppDbContext>(options =>
        options.UseSqlServer(
            builder.Configuration.GetConnectionString("DefaultConnection")));

    //builder.Services.AddDbContext<WifiDbContext>(options =>
    //    options.UseSqlServer(builder.Configuration.GetConnectionString("WifiConnection")));

    builder.Services.AddMemoryCache();
    builder.Services.AddHttpClient("KpiApi", client =>
    {
        client.Timeout = TimeSpan.FromSeconds(60);
    });

    // Evaluators, Clients & Services
    builder.Services.AddScoped<IKpiApiClient, KpiApiClient>();
    builder.Services.AddScoped<IPromotionRuleEvaluator, JrToCcEvaluator>();
    builder.Services.AddScoped<IPromotionRuleEvaluator, CcToSr1Evaluator>();
    builder.Services.AddScoped<IPromotionRuleEvaluator, Sr1ToSr2Evaluator>();
    builder.Services.AddScoped<IPromotionService, PromotionService>();

    builder.Services.AddHostedService<PromotionWorker>();

    var host = builder.Build();
    await host.RunAsync();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Host TERMINATED unexpectedly");
}
finally
{
    Log.Information("Host STOPPED");
    await Log.CloseAndFlushAsync();
}


//using CrewPromotion.Worker;

//var builder = Host.CreateApplicationBuilder(args);
//builder.Services.AddHostedService<Worker>();

//var host = builder.Build();
//host.Run();
