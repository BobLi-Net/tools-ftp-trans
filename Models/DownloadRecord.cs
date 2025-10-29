namespace FTPTrans.Models;

public class DownloadRecord
{
    public int Id { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string FtpPath { get; set; } = string.Empty;
    public string LocalPath { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public DateTime DownloadedAtUtc { get; set; } = DateTime.UtcNow;
}


