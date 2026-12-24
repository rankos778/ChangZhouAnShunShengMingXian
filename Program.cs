global using SqlSugar;
global using Furion;
global using Furion.DependencyInjection;
global using SimpleRedis;
global using SimpleSqlSugar;
global using SimpleFurion;
global using SimpleMQTT;
using ChangZhouAnShunShengMingXian;
using ChangZhouAnShunShengMingXian.Helper;
using ChangZhouAnShunShengMingXian.Services;
using System.Net.Security;
using System.Security.Cryptography;

Console.OutputEncoding = System.Text.Encoding.UTF8;
try
{
    Console.Title = "常州安顺生命线转发服务";
}
catch { }
if (args.Length > 0 && args[0] is "--list-pending-ssjc" or "--clear-pending-ssjc")
{
    var maintenanceConfig = new Microsoft.Extensions.Configuration.ConfigurationBuilder()
        .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "appsettings.Production.json"), optional: true)
        .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "appsettings.Publish.local.json"), optional: true)
        .AddEnvironmentVariables()
        .Build();
    var ledger = new AnShunSendLedger(maintenanceConfig);
    await ledger.InitializeAsync(CancellationToken.None);
    var pending = await ledger.ListPendingRealtimeAsync(CancellationToken.None);
    if (args[0] == "--list-pending-ssjc")
    {
        Console.WriteLine($"待确认 ssjc 记录：{pending.Count} 条");
        foreach (var item in pending)
            Console.WriteLine($"ProID={item.ProId} SourceKey={item.SourceKey} CreateTime={item.CreateTime}");
    }
    else
    {
        if (args.Length != 3 || !int.TryParse(args[1], out var proId) ||
            !pending.Any(item => item.ProId == proId && item.SourceKey == args[2]))
            throw new ArgumentException("用法：--clear-pending-ssjc <ProID> <SourceKey>；仅支持清除已列出的单条 Pending。 ");
        var backupPath = ledger.DatabasePath + ".bak-" + DateTime.Now.ToString("yyyyMMddHHmmss");
        using (var source = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={ledger.DatabasePath}"))
        using (var backup = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={backupPath}"))
        {
            source.Open();
            backup.Open();
            source.BackupDatabase(backup);
        }
        await ledger.CancelPendingRowAsync(proId, "ssjc", args[2], CancellationToken.None);
        Console.WriteLine($"已清除单条 ssjc Pending；台账备份：{backupPath}");
    }
    return;
}
Serve.Run(GenericRunOptions.Default
    .ConfigureBuilder(hostBuilder =>
    {
        hostBuilder.ConfigureAppConfiguration((_, configurationBuilder) =>
        {
            configurationBuilder.AddJsonFile(
                Path.Combine(AppContext.BaseDirectory, "appsettings.Publish.local.json"),
                optional: true, reloadOnChange: false);
            configurationBuilder.AddEnvironmentVariables();
        });
        hostBuilder.UseLoggingFile(true);
        hostBuilder.UseWindowsService();
        hostBuilder.ConfigureServices((hostContext, services) =>
        {
            services.AddConfigurableOptions<ProInfoOptions>();
            services.AddHttpClient<AnShunApiClient>()
                .ConfigurePrimaryHttpMessageHandler(provider =>
                {
                    var configuration = provider.GetRequiredService<IConfiguration>();
                    var fingerprint = configuration["AnShun:TlsCertificateSha256"];
                    var handler = new HttpClientHandler { AllowAutoRedirect = false };
                    if (!string.IsNullOrWhiteSpace(fingerprint))
                    {
                        var expected = Convert.FromHexString(fingerprint.Trim());
                        handler.ServerCertificateCustomValidationCallback = (request, certificate, _, errors) =>
                        {
                            if (errors == SslPolicyErrors.None) return true;
                            return errors == SslPolicyErrors.RemoteCertificateNameMismatch
                                && request.RequestUri?.Host == "58.216.242.6"
                                && request.RequestUri.Port == 6001
                                && certificate is not null
                                && CryptographicOperations.FixedTimeEquals(
                                    expected, SHA256.HashData(certificate.RawData));
                        };
                    }
                    return handler;
                });
            services.AddSingleton<AnShunSendLedger>();
            services.AddTransient<AnShunBaseDataSyncService>();
            services.AddSingleton<AnShunRealtimeService>();
            services.AddSingleton<AnShunRealtimeQueueState>();
            var configuration = hostContext.Configuration;
            services.AddMqttClientManager(configuration);
            services.AddSimpleRedis();//redisע��
            services.AddRemoteRequest(option =>
{
    option.AddHttpClient(string.Empty, c =>
    {
        var url = App.Configuration["RemoteSettings:Url"];
        c.BaseAddress = new Uri(url);
        c.DefaultRequestHeaders.Add("Accept", "application/json");
        c.Timeout = TimeSpan.FromSeconds(20);
    });

});//Զ������

            var config = configuration.GetSection("ConnectionStrings:Sqlserver")
                .Get<List<ConnectionConfig>>() ?? new List<ConnectionConfig>();
            services.AddSqlSugar(config).OutPutSql(App.HostEnvironment.IsDevelopment());//ע��sqlsugar
        });
        return hostBuilder;
    }));
