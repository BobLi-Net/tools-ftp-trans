using FTPTrans.Services;
using FreeSql;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Serilog;

// 读取配置
var configuration = new ConfigurationBuilder()
    .SetBasePath(Directory.GetCurrentDirectory())
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
    .Build();

// 配置Serilog
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(configuration)
    .CreateLogger();

// 创建服务容器
var services = new ServiceCollection();

// 配置日志
services.AddLogging(builder =>
{
    builder.AddSerilog();
});

// 注册服务
var connStr = configuration["ConnectionStrings:Default"] ?? "Data Source=ftptrans.db";
var fsql = new FreeSqlBuilder()
    .UseConnectionString(DataType.Sqlite, connStr)
    .UseAutoSyncStructure(true)
    .Build();
services.AddSingleton<IFreeSql>(fsql);
services.AddSingleton<FtpDownloader>();
services.AddScoped<DownloadRecordService>();

// 构建服务提供者
var serviceProvider = services.BuildServiceProvider();

// 初始化数据库（FreeSql已开启自动建表）

// 获取日志记录器和服务
var logger = serviceProvider.GetRequiredService<ILogger<Program>>();
var ftpDownloader = serviceProvider.GetRequiredService<FtpDownloader>();

try
{
    logger.LogInformation("FTP文件下载程序启动");

    // 读取FTP配置
    var ftpPath = configuration["FtpSettings:Path"] 
        ?? throw new InvalidOperationException("未配置FTP路径");
    var username = configuration["FtpSettings:Username"] 
        ?? throw new InvalidOperationException("未配置FTP用户名");
    var password = configuration["FtpSettings:Password"] 
        ?? throw new InvalidOperationException("未配置FTP密码");
    var downloadPath = configuration["FtpSettings:DownloadPath"] 
        ?? throw new InvalidOperationException("未配置下载路径");

    logger.LogInformation("FTP配置:");
    logger.LogInformation("  FTP路径: {FtpPath}", ftpPath);
    logger.LogInformation("  用户名: {Username}", username);
    logger.LogInformation("  下载路径: {DownloadPath}", downloadPath);

    // 执行下载
    var downloadedFile = await ftpDownloader.DownloadLatestFileAsync(
        ftpPath, 
        username, 
        password, 
        downloadPath);

    if (downloadedFile != null)
    {
        logger.LogInformation("下载完成！文件路径: {FilePath}", downloadedFile);
    }
    else
    {
        logger.LogWarning("未找到可下载的文件");
    }
}
catch (Exception ex)
{
    logger.LogError(ex, "程序执行出错");
    Environment.ExitCode = 1;
}
finally
{
    logger.LogInformation("程序退出");
    
    // 关闭并刷新Serilog
    Log.CloseAndFlush();
}

