using FTPTrans.Models;
using FreeSql;

namespace FTPTrans.Services;

public class DownloadRecordService
{
    private readonly IFreeSql _fsql;

    public DownloadRecordService(IFreeSql fsql)
    {
        _fsql = fsql;
    }

    public async Task<DownloadRecord> AddAsync(string ftpPath, string fileName, string localPath, long fileSizeBytes)
    {
        var record = new DownloadRecord
        {
            FtpPath = ftpPath,
            FileName = fileName,
            LocalPath = localPath,
            FileSizeBytes = fileSizeBytes,
            DownloadedAtUtc = DateTime.UtcNow
        };

        await _fsql.Insert(record).ExecuteAffrowsAsync();
        return record;
    }

    public Task<bool> ExistsAsync(string ftpPath, string fileName)
    {
        return _fsql.Select<DownloadRecord>()
            .Where(x => x.FtpPath == ftpPath && x.FileName == fileName)
            .AnyAsync();
    }
}


