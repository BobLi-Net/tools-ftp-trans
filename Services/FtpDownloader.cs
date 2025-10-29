using System.Net;
using System.Text;
using Microsoft.Extensions.Logging;

using FTPTrans.Models;
namespace FTPTrans.Services;

/// <summary>
/// FTP下载服务
/// </summary>
public class FtpDownloader
{
    private readonly ILogger<FtpDownloader> _logger;
    private readonly DownloadRecordService _recordService;

    public FtpDownloader(ILogger<FtpDownloader> logger, DownloadRecordService recordService)
    {
        _logger = logger;
        _recordService = recordService;
    }

    /// <summary>
    /// 从FTP目录下载最新的文件
    /// </summary>
    /// <param name="ftpPath">FTP路径</param>
    /// <param name="username">用户名</param>
    /// <param name="password">密码</param>
    /// <param name="downloadPath">下载到的本地路径</param>
    /// <returns>下载的文件路径，失败返回null</returns>
    public async Task<string?> DownloadLatestFileAsync(
        string ftpPath, 
        string username, 
        string password, 
        string downloadPath)
    {
        try
        {
            _logger.LogInformation("开始连接FTP服务器: {FtpPath}", ftpPath);

            // 获取FTP目录中的文件列表
            var fileList = await ListFilesAsync(ftpPath, username, password);
            
            if (!fileList.Any())
            {
                _logger.LogWarning("FTP目录中没有找到任何文件");
                return null;
            }

            // 找到最新的文件
            var latestFile = fileList.OrderByDescending(f => f.ModifiedDate).First();
            _logger.LogInformation("找到最新文件: {FileName}, 修改时间: {ModifiedDate}", 
                latestFile.FileName, latestFile.ModifiedDate);

            // 下载文件
            var localFilePath = Path.Combine(downloadPath, latestFile.FileName);
            await DownloadFileAsync(
                $"{ftpPath}/{latestFile.FileName}", 
                username, 
                password, 
                localFilePath);

            _logger.LogInformation("文件下载成功: {LocalFilePath}", localFilePath);

            // 写入下载记录
            await _recordService.AddAsync(
                ftpPath,
                latestFile.FileName,
                localFilePath,
                new System.IO.FileInfo(localFilePath).Length);

            return localFilePath;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "下载文件时发生错误");
            throw;
        }
    }

    /// <summary>
    /// 获取FTP目录中的文件列表
    /// </summary>
    private async Task<List<FileInfo>> ListFilesAsync(string ftpPath, string username, string password)
    {
        var fileList = new List<FileInfo>();

        try
        {
            var request = (FtpWebRequest)WebRequest.Create(new Uri(ftpPath));
            request.Credentials = new NetworkCredential(username, password);
            request.Method = WebRequestMethods.Ftp.ListDirectoryDetails;
            request.UseBinary = true;

            using var response = (FtpWebResponse)await request.GetResponseAsync();
            using var responseStream = response.GetResponseStream();
            using var reader = new StreamReader(responseStream, Encoding.UTF8);

            while (await reader.ReadLineAsync() is { } line)
            {
                var fileInfo = ParseFileInfo(line);
                if (fileInfo != null)
                {
                    fileList.Add(fileInfo);
                }
            }

            _logger.LogInformation("获取到 {Count} 个文件", fileList.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "获取FTP文件列表时发生错误");
            throw;
        }

        return fileList;
    }

    /// <summary>
    /// 下载文件
    /// </summary>
    private async Task DownloadFileAsync(
        string ftpFilePath, 
        string username, 
        string password, 
        string localFilePath)
    {
        try
        {
            // 确保本地目录存在
            var directory = Path.GetDirectoryName(localFilePath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var request = (FtpWebRequest)WebRequest.Create(new Uri(ftpFilePath));
            request.Credentials = new NetworkCredential(username, password);
            request.Method = WebRequestMethods.Ftp.DownloadFile;
            request.UseBinary = true;

            using var response = (FtpWebResponse)await request.GetResponseAsync();
            using var responseStream = response.GetResponseStream();
            using var fileStream = new FileStream(localFilePath, FileMode.Create);

            await responseStream!.CopyToAsync(fileStream);

            _logger.LogInformation("文件下载完成: {FileName}, 大小: {Size} bytes", 
                localFilePath, new System.IO.FileInfo(localFilePath).Length);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "下载文件 {FilePath} 时发生错误", ftpFilePath);
            throw;
        }
    }

    /// <summary>
    /// 解析FTP文件列表中的行信息
    /// </summary>
    private FileInfo? ParseFileInfo(string line)
    {
        if (string.IsNullOrWhiteSpace(line))
            return null;

        // Windows FTP格式: 01-01-23  12:00AM            12345 filename.txt
        // Unix FTP格式: -rw-r--r-- 1 owner group 12345 Jan 1 12:00 filename.txt

        var parts = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        
        if (parts.Length < 4)
            return null;

        // 跳过目录标记
        if (line.StartsWith("d"))
            return null;

        try
        {
            DateTime modifiedDate = DateTime.MinValue;
            long fileSize = 0;

            // 尝试解析文件名（通常在最后）
            var fileName = parts.Last();

            // 尝试查找文件大小（通常是数字）
            foreach (var part in parts)
            {
                if (long.TryParse(part, out var size) && size > 0)
                {
                    fileSize = size;
                    break;
                }
            }

            // 尝试解析日期时间
            for (int i = 0; i < parts.Length - 1; i++)
            {
                if (DateTime.TryParse(parts[i] + " " + parts[i + 1], out var date))
                {
                    modifiedDate = date;
                    break;
                }
            }

            return new FileInfo
            {
                FileName = fileName,
                FileSize = fileSize,
                ModifiedDate = modifiedDate != DateTime.MinValue ? modifiedDate : DateTime.Now
            };
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// 文件信息类
    /// </summary>
    public class FileInfo
    {
        public string FileName { get; set; } = string.Empty;
        public long FileSize { get; set; }
        public DateTime ModifiedDate { get; set; }
    }
}

