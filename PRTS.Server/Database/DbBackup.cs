using System.IO.Compression;

using NiveraAPI.Logs;
using NiveraAPI.Extensions;

using NiveraAPI.IO.Configs;
using PRTS.Core.Attributes;

namespace PRTS.Database;

/// <summary>
/// Provides static functionality for managing database backups, including performing
/// backups, setting configuration parameters, and maintaining backup retention policies.
/// </summary>
public static class DbBackup
{
    private static volatile LogSink log = LogManager.GetSource("Database", "Backup");

    /// <summary>
    /// Specifies the directory path where database backups will be stored.
    /// This value determines the location that the backup files are written to
    /// during the backup operations.
    /// </summary>
    [Config("db-backup", "path", "The path to the directory where database backups will be stored.")]
    public static volatile string BackupPath = "db-backups";

    /// <summary>
    /// Specifies the maximum number of database backup files to retain in the backup directory.
    /// When the number of backups in the directory exceeds this value, the oldest backups
    /// will be deleted to make room for new ones.
    /// </summary>
    [Config("db-backup", "count", "The maximum number of database backups to retain.")]
    public static volatile int BackupCount = 10;

    /// <summary>
    /// Specifies the interval, in seconds, between consecutive database backup operations.
    /// This value determines how frequently the system will automatically perform database backups.
    /// </summary>
    [Config("db-backup", "interval", "The interval in seconds between database backups.")]
    public static volatile int BackupInterval = 360;

    /// <summary>
    /// Executes a database backup by creating a compressed archive of the database directory
    /// and managing the backup directory to limit the number of retained backups.
    /// </summary>
    public static void DoBackup()
    {
        try
        {
            log.Info("Starting backup ..");
            
            var files = Directory.GetFiles(BackupPath);

            if (files.Length >= BackupCount)
            {
                log.Warn("Backup count reached, deleting oldest backup");
                
                var mostRecentFile = files.OrderByDescending(f =>
                {
                    if (TryExtractDate(f, out var date))
                        return date;

                    return DateTime.MinValue;
                }).First();

                log.Warn($"Deleting file &3{Path.GetFileName(mostRecentFile)}&r");
                
                File.Delete(mostRecentFile);
            }

            log.Info("Archiving database ..");
            
            var input = DbManager.Storage.Path;
            var output = Path.Combine(BackupPath, CreateFileName());
            var size = ZipDirectory(input, output);
            
            log.Info($"Database archive size: &3{size / 1024}kB&r");
        }
        catch (Exception ex)
        {
            log.Error(ex);
        }
    }

    /// <summary>
    /// Creates a zip archive of the specified directory and writes it to the specified output location.
    /// </summary>
    /// <param name="directoryPath">The path of the directory to be compressed into a zip archive.</param>
    /// <param name="outputPath">The file path where the resulting zip archive will be saved.</param>
    public static long ZipDirectory(string directoryPath, string outputPath)
    {
        using (var memoryStream = new MemoryStream())
        {
            try
            {
                ZipFile.CreateFromDirectory(directoryPath, memoryStream, CompressionLevel.Fastest, true);

                File.WriteAllBytes(outputPath, memoryStream.ToArray());
                return memoryStream.Length;
            }
            catch (Exception ex)
            {
                log.Error(ex);
                return 0;
            }
        }
    }

    /// <summary>
    /// Generates a unique file name for a database backup using the current UTC timestamp.
    /// </summary>
    /// <returns>
    /// A string representing the generated file name, formatted as "Backup-{Ticks}.zip",
    /// where {Ticks} is the number of ticks since 0001-01-01 00:00:00 UTC.
    /// </returns>
    public static string CreateFileName()
        => $"Backup-{DateTime.UtcNow.Ticks}.zip";

    /// <summary>
    /// Attempts to extract a UTC date and time from the provided file name.
    /// </summary>
    /// <param name="fileName">The name of the file, potentially containing a timestamp.</param>
    /// <param name="utcTime">
    /// When this method returns, contains the parsed UTC date and time if the extraction was successful; otherwise, the default value of <see cref="DateTime"/>.
    /// </param>
    /// <returns>
    /// A boolean value indicating whether the extraction of the date and time was successful.
    /// </returns>
    public static bool TryExtractDate(string fileName, out DateTime utcTime)
    {
        utcTime = default;
        fileName = Path.GetFileNameWithoutExtension(fileName);

        if (!fileName.TrySplit('-', true, 2, out var parts))
            return false;
        
        if (!long.TryParse(parts[1], out var ticks))
            return false;

        utcTime = new DateTime(ticks, DateTimeKind.Utc);
        return true;
    }

    private static async Task UpdateAsync()
    {
        while (true)
        {
            await Task.Delay(BackupInterval * 1000);

            try
            {
                DoBackup();
            }
            catch (Exception ex)
            {
                log.Error(ex);
            }
        }
    }

    [Init]
    private static void Initialize()
    {
        BackupPath = Path.Combine(Directory.GetCurrentDirectory(), BackupPath);
        
        if (!Directory.Exists(BackupPath))
            Directory.CreateDirectory(BackupPath);
        
        Task.Run(UpdateAsync);
    }
}