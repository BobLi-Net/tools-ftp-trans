# FTPTrans

基于.NET 8的FTP文件下载工具，用于从指定FTP目录中下载最新的文件。

## 功能特性

- ✅ 自动连接FTP服务器
- ✅ 列出FTP目录中的所有文件
- ✅ 自动识别并下载最新的文件（按修改时间排序）
- ✅ 支持配置文件方式设置FTP参数
- ✅ 完整的日志记录（基于Serilog）
- ✅ 同时输出到控制台和文件
- ✅ 日志按天滚动，保留30天
- ✅ 异常处理和错误提示

## 项目结构

```
FTPTrans/
├── Program.cs                  # 主程序入口
├── Services/
│   └── FtpDownloader.cs       # FTP下载服务类
├── appsettings.json           # 配置文件
├── Services/
│   └── DownloadRecordService.cs # 下载记录服务（FreeSql）
├── Models/
│   └── DownloadRecord.cs     # 下载记录实体
└── FTPTrans.csproj            # 项目文件
```

## 配置说明

在 `appsettings.json` 中配置FTP连接参数和日志设置：

### FTP配置

```json
{
  "FtpSettings": {
    "Path": "ftp://localhost/path/to/files",  // FTP服务器路径
    "Username": "your_username",               // FTP用户名
    "Password": "your_password",               // FTP密码
    "DownloadPath": "./Downloads"              // 本地下载路径
  }
}
```

**FTP配置项说明**：
- **Path**: FTP服务器路径，例如 `ftp://192.168.1.100/files` 或 `ftp://example.com/data`
- **Username**: FTP登录用户名
- **Password**: FTP登录密码
- **DownloadPath**: 文件下载到的本地目录路径

### Serilog日志配置

项目使用Serilog进行日志记录，主要配置如下：

```json
{
  "Serilog": {
    "MinimumLevel": {
      "Default": "Information",
      "Override": {
        "Microsoft": "Warning",
        "System": "Warning"
      }
    },
    "WriteTo": [
      {
        "Name": "Console"
      },
      {
        "Name": "File",
        "Args": {
          "path": "logs/ftptrans-.log",
          "rollingInterval": "Day",
          "retainedFileCountLimit": 30
        }
      }
    ]
  }
}
```

**日志特性**：
- 同时输出到控制台和文件
- 日志文件存储在 `logs` 目录
- 按天滚动，自动按日期命名
- 自动保留最近30天的日志文件
- 自动包含时间戳、日志级别、机器名和线程ID

## 使用方法

### 1. 安装.NET 8 SDK

确保已安装.NET 8 SDK或更高版本。可以从 [Microsoft官网](https://dotnet.microsoft.com/download) 下载。

### 2. 配置appsettings.json

编辑 `appsettings.json` 文件，填入您的FTP服务器信息与SQLite连接串（默认 `Data Source=ftptrans.db` 可不改）。

### 3. 编译项目

```bash
dotnet build
```

### 4. 运行程序

```bash
dotnet run
```

或者发布后运行：

```bash
dotnet publish -c Release
./bin/Release/net8.0/publish/FTPTrans.exe
```

## 工作原理

1. 程序启动后读取 `appsettings.json` 配置文件
2. 连接到指定的FTP服务器
3. 获取FTP目录中的文件列表
4. 按照文件的修改时间排序，找到最新的文件
5. 下载最新文件到本地指定目录
6. 记录操作日志
7. 将下载记录写入 SQLite（文件名、FTP路径、本地路径、大小、时间）

## 注意事项

- 确保FTP服务器地址、用户名和密码正确
- 确保FTP服务器支持列目录操作
- 确保有足够的磁盘空间存放下载的文件
- 如果FTP服务器使用SSL/TLS加密，可能需要使用其他FTP库（如FluentFTP）
- 建议在生产环境中使用环境变量或密钥管理服务存储敏感信息

## 扩展建议

- 支持下载指定文件名的文件
- 支持下载所有文件（不只是最新的）
- 支持增量下载（跳过已下载的文件）
- 支持FTP over SSL (FTPS) 和安全FTP (SFTP)
- 支持定时任务自动下载
- 支持并行下载多个文件

## 日志说明

### 控制台输出
程序运行时，日志会实时显示在控制台，格式如下：
```
[2024-01-01 12:00:00.000 +08:00] [INF] FTP文件下载程序启动
[2024-01-01 12:00:00.100 +08:00] [INF] 开始连接FTP服务器: ftp://example.com/files
```

### 文件日志
所有日志同时保存到 `logs` 目录下，文件名格式：`ftptrans-YYYYMMDD.log`

### 日志级别
- **Information**: 普通信息（默认级别）
- **Warning**: 警告信息
- **Error**: 错误信息
- **Debug**: 调试信息（默认关闭）

## 技术栈

- .NET 8.0
- Microsoft.Extensions.Configuration
- Microsoft.Extensions.Logging
- Microsoft.Extensions.DependencyInjection
- FreeSql + Sqlite（存储下载记录）
- **Serilog** - 强大的日志框架
  - Serilog.Sinks.Console - 控制台输出
  - Serilog.Sinks.File - 文件输出
  - Serilog.Settings.Configuration - 配置文件支持

## 许可证

MIT License

