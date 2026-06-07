using System.Data;
using System.Runtime.InteropServices;
using Dapper;
using MySqlConnector;

namespace BYTeLog.Core.Database;

/// <summary>
/// Database connection factory and context for BYTeLog.
/// Manages MySQL connections using the connection string from configuration.
/// </summary>
public sealed class DbContext : IDisposable
{
    private readonly string _connectionString;
    private IDbConnection? _connection;
    private bool _disposed;

    private static DbContext? _instance;
    private static readonly object Lock = new();

    /// <summary>
    /// Singleton instance of the database context.
    /// </summary>
    public static DbContext Instance
    {
        get
        {
            if (_instance == null)
            {
                lock (Lock)
                {
                    _instance ??= new DbContext();
                }
            }
            return _instance;
        }
    }

    private DbContext()
    {
        // Try to load from APP_SETTING table first, then fallback to config file
        _connectionString = LoadConnectionString();
    }

    private string LoadConnectionString()
    {
        // First, try to load from local encrypted config
        var configPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "BYTeLog",
            "config.enc");

        if (File.Exists(configPath))
        {
            var encrypted = File.ReadAllBytes(configPath);
            var decrypted = EncryptionHelper.Decrypt(encrypted, "BYTeLogKey2024!");
            return System.Text.Encoding.UTF8.GetString(decrypted);
        }

        // Fallback: bootstrap connection to read from APP_SETTING
        var bootstrapConn = new MySqlConnection(
            "Server=localhost;Database=bytelog_db;Uid=root;Pwd=;");
        
        try
        {
            const string sql = "SELECT SettingValue FROM APP_SETTING WHERE SettingKey = 'ConnectionString'";
            return bootstrapConn.QueryFirstOrDefault<string>(sql) 
                   ?? throw new InvalidOperationException("Connection string not found in APP_SETTING table.");
        }
        catch
        {
            // Last resort: default connection string
            return "Server=localhost;Database=bytelog_db;Uid=root;Pwd=;";
        }
    }

    /// <summary>
    /// Gets or creates the database connection.
    /// </summary>
    public IDbConnection Connection
    {
        get
        {
            if (_connection == null || _connection.State != ConnectionState.Open)
            {
                _connection = new MySqlConnection(_connectionString);
                _connection.Open();
            }
            return _connection;
        }
    }

    /// <summary>
    /// Executes a query and returns the results.
    /// </summary>
    public async Task<IEnumerable<T>> QueryAsync<T>(string sql, object? param = null)
    {
        return await Connection.QueryAsync<T>(sql, param);
    }

    /// <summary>
    /// Executes a query and returns a single result.
    /// </summary>
    public async Task<T?> QueryFirstOrDefaultAsync<T>(string sql, object? param = null)
    {
        return await Connection.QueryFirstOrDefaultAsync<T>(sql, param);
    }

    /// <summary>
    /// Executes a command and returns the number of affected rows.
    /// </summary>
    public async Task<int> ExecuteAsync(string sql, object? param = null)
    {
        return await Connection.ExecuteAsync(sql, param);
    }

    /// <summary>
    /// Tests the database connection.
    /// </summary>
    public async Task<bool> TestConnectionAsync()
    {
        try
        {
            const string testSql = "SELECT 1";
            await Connection.QueryFirstOrDefaultAsync<int>(testSql);
            return true;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Updates the connection string in both database and local config.
    /// </summary>
    public void UpdateConnectionString(string newConnectionString)
    {
        // Encrypt and save locally
        var configDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "BYTeLog");
        
        Directory.CreateDirectory(configDir);
        
        var configPath = Path.Combine(configDir, "config.enc");
        var encrypted = EncryptionHelper.Encrypt(
            System.Text.Encoding.UTF8.GetBytes(newConnectionString),
            "BYTeLogKey2024!");
        
        File.WriteAllBytes(configPath, encrypted);

        // Also update in database if possible
        try
        {
            const string updateSql = @"
                INSERT INTO APP_SETTING (SettingKey, SettingValue, Description)
                VALUES ('ConnectionString', @ConnectionString, 'Encrypted database connection string')
                ON DUPLICATE KEY UPDATE SettingValue = @ConnectionString";
            
            Connection.Execute(updateSql, new { ConnectionString = newConnectionString });
        }
        catch
        {
            // Database might not be accessible yet
        }
    }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    private void Dispose(bool disposing)
    {
        if (!_disposed && disposing)
        {
            _connection?.Dispose();
            _connection = null;
        }
        _disposed = true;
    }
}

/// <summary>
/// Helper class for simple encryption of connection strings.
/// </summary>
public static class EncryptionHelper
{
    public static byte[] Encrypt(byte[] data, string key)
    {
        // Simple XOR encryption for demo purposes
        // In production, use AES-GCM from System.Security.Cryptography
        var keyBytes = System.Text.Encoding.UTF8.GetBytes(key);
        var result = new byte[data.Length];
        
        for (int i = 0; i < data.Length; i++)
        {
            result[i] = (byte)(data[i] ^ keyBytes[i % keyBytes.Length]);
        }
        
        return result;
    }

    public static byte[] Decrypt(byte[] data, string key)
    {
        // XOR is symmetric
        return Encrypt(data, key);
    }
}
