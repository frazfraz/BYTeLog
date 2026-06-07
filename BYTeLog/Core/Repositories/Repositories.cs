using BYTeLog.Core.Database;
using BYTeLog.Core.Models;
using Dapper;

namespace BYTeLog.Core.Repositories;

/// <summary>
/// Repository for Student-related database operations.
/// </summary>
public interface IStudentRepository
{
    Task<IEnumerable<Student>> GetAllAsync();
    Task<Student?> GetByIdAsync(int id);
    Task<Student?> GetByEmailAsync(string email);
    Task<IEnumerable<Student>> SearchAsync(string searchTerm, int? yearLevel = null, char? section = null, string? status = null);
    Task<int> CreateAsync(Student student);
    Task<int> UpdateAsync(Student student);
    Task<int> ArchiveAsync(int studentId, string reason);
    Task<int> RestoreAsync(int studentId);
}

public class StudentRepository : IStudentRepository
{
    private readonly DbContext _db;

    public StudentRepository(DbContext db)
    {
        _db = db;
    }

    public async Task<IEnumerable<Student>> GetAllAsync()
    {
        const string sql = "SELECT * FROM STUDENT ORDER BY LastName, FirstName";
        return await _db.QueryAsync<Student>(sql);
    }

    public async Task<Student?> GetByIdAsync(int id)
    {
        const string sql = "SELECT * FROM STUDENT WHERE Student_ID = @Student_ID";
        return await _db.QueryFirstOrDefaultAsync<Student>(sql, new { Student_ID = id });
    }

    public async Task<Student?> GetByEmailAsync(string email)
    {
        const string sql = "SELECT * FROM STUDENT WHERE Email = @Email";
        return await _db.QueryFirstOrDefaultAsync<Student>(sql, new { Email = email });
    }

    public async Task<IEnumerable<Student>> SearchAsync(string searchTerm, int? yearLevel = null, char? section = null, string? status = null)
    {
        var sql = @"
            SELECT * FROM STUDENT 
            WHERE (FirstName LIKE @Search OR LastName LIKE @Search OR Student_ID LIKE @Search OR Email LIKE @Search)";

        var parameters = new DynamicParameters();
        parameters.Add("Search", $"%{searchTerm}%");

        if (yearLevel.HasValue)
        {
            sql += " AND YearLevel = @YearLevel";
            parameters.Add("YearLevel", yearLevel.Value);
        }

        if (section.HasValue)
        {
            sql += " AND Section = @Section";
            parameters.Add("Section", section.Value.ToString());
        }

        if (!string.IsNullOrEmpty(status))
        {
            sql += " AND Status = @Status";
            parameters.Add("Status", status);
        }

        sql += " ORDER BY LastName, FirstName";

        return await _db.QueryAsync<Student>(sql, parameters);
    }

    public async Task<int> CreateAsync(Student student)
    {
        const string sql = @"
            INSERT INTO STUDENT (Student_ID, FirstName, LastName, MiddleName, ExtensionName, Birthdate, Email, Phone, YearLevel, Section, Status, DateRegistered)
            VALUES (@Student_ID, @FirstName, @LastName, @MiddleName, @ExtensionName, @Birthdate, @Email, @Phone, @YearLevel, @Section, @Status, @DateRegistered)";

        return await _db.ExecuteAsync(sql, student);
    }

    public async Task<int> UpdateAsync(Student student)
    {
        const string sql = @"
            UPDATE STUDENT 
            SET FirstName = @FirstName, LastName = @LastName, MiddleName = @MiddleName, ExtensionName = @ExtensionName,
                Birthdate = @Birthdate, Email = @Email, Phone = @Phone, YearLevel = @YearLevel, Section = @Section, Status = @Status, PhotoPath = @PhotoPath
            WHERE Student_ID = @Student_ID";

        return await _db.ExecuteAsync(sql, student);
    }

    public async Task<int> ArchiveAsync(int studentId, string reason)
    {
        using var transaction = _db.Connection.BeginTransaction();
        try
        {
            // Update student status
            const string updateSql = "UPDATE STUDENT SET Status = @Reason WHERE Student_ID = @Student_ID";
            await _db.ExecuteAsync(updateSql, new { Student_ID = studentId, Reason }, transaction);

            // Insert archive record
            const string insertSql = @"
                INSERT INTO ARCHIVE (Student_ID, Reason, DateArchived, DateToExpire)
                VALUES (@Student_ID, @Reason, @DateArchived, @DateToExpire)";
            
            await _db.ExecuteAsync(insertSql, new
            {
                Student_ID = studentId,
                Reason = reason,
                DateArchived = DateTime.Now,
                DateToExpire = DateTime.Now.AddYears(1)
            }, transaction);

            transaction.Commit();
            return 1;
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public async Task<int> RestoreAsync(int studentId)
    {
        using var transaction = _db.Connection.BeginTransaction();
        try
        {
            // Delete archive record
            const string deleteSql = "DELETE FROM ARCHIVE WHERE Student_ID = @Student_ID";
            await _db.ExecuteAsync(deleteSql, new { Student_ID = studentId }, transaction);

            // Restore student status
            const string updateSql = "UPDATE STUDENT SET Status = 'Enrolled' WHERE Student_ID = @Student_ID";
            await _db.ExecuteAsync(updateSql, new { Student_ID = studentId }, transaction);

            transaction.Commit();
            return 1;
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }
}

/// <summary>
/// Repository for User-related database operations.
/// </summary>
public interface IUserRepository
{
    Task<User?> GetByUsernameAsync(string username);
    Task<User?> GetByStudentIdAsync(int studentId);
    Task<int> CreateAsync(User user);
    Task<int> UpdateAsync(User user);
    Task<int> UpdateLoginAttemptsAsync(int userId, int attempts, DateTime? lockedUntil);
    Task<int> ResetPasswordAsync(int userId, string newPasswordHash);
    Task<int> UnlockAccountAsync(int userId);
}

public class UserRepository : IUserRepository
{
    private readonly DbContext _db;

    public UserRepository(DbContext db)
    {
        _db = db;
    }

    public async Task<User?> GetByUsernameAsync(string username)
    {
        const string sql = @"
            SELECT u.*, s.FirstName, s.LastName, r.Title AS RoleTitle, r.Role_ID
            FROM USER u
            INNER JOIN STUDENT s ON u.Student_ID = s.Student_ID
            INNER JOIN ROLE r ON u.Role_ID = r.Role_ID
            WHERE u.Username = @Username AND u.IsActive = 1";

        return await _db.QueryFirstOrDefaultAsync<User>(sql, new { Username = username });
    }

    public async Task<User?> GetByStudentIdAsync(int studentId)
    {
        const string sql = @"
            SELECT u.*, s.FirstName, s.LastName, r.Title AS RoleTitle, r.Role_ID
            FROM USER u
            INNER JOIN STUDENT s ON u.Student_ID = s.Student_ID
            INNER JOIN ROLE r ON u.Role_ID = r.Role_ID
            WHERE u.Student_ID = @Student_ID AND u.IsActive = 1";

        return await _db.QueryFirstOrDefaultAsync<User>(sql, new { Student_ID = studentId });
    }

    public async Task<int> CreateAsync(User user)
    {
        const string sql = @"
            INSERT INTO USER (Student_ID, Username, PasswordHash, RecoveryPinHash, Role_ID)
            VALUES (@Student_ID, @Username, @PasswordHash, @RecoveryPinHash, @Role_ID)";

        return await _db.ExecuteAsync(sql, user);
    }

    public async Task<int> UpdateAsync(User user)
    {
        const string sql = @"
            UPDATE USER 
            SET Username = @Username, PasswordHash = @PasswordHash, RecoveryPinHash = @RecoveryPinHash, 
                Role_ID = @Role_ID, IsActive = @IsActive
            WHERE User_ID = @User_ID";

        return await _db.ExecuteAsync(sql, user);
    }

    public async Task<int> UpdateLoginAttemptsAsync(int userId, int attempts, DateTime? lockedUntil)
    {
        const string sql = @"
            UPDATE USER 
            SET LoginFailedAttempts = @Attempts, LoginLockedUntil = @LockedUntil
            WHERE User_ID = @User_ID";

        return await _db.ExecuteAsync(sql, new { User_ID = userId, Attempts = attempts, LockedUntil = lockedUntil });
    }

    public async Task<int> ResetPasswordAsync(int userId, string newPasswordHash)
    {
        const string sql = @"
            UPDATE USER 
            SET PasswordHash = @PasswordHash, LoginFailedAttempts = 0, LoginLockedUntil = NULL
            WHERE User_ID = @User_ID";

        return await _db.ExecuteAsync(sql, new { User_ID = userId, PasswordHash = newPasswordHash });
    }

    public async Task<int> UnlockAccountAsync(int userId)
    {
        const string sql = @"
            UPDATE USER 
            SET LoginFailedAttempts = 0, LoginLockedUntil = NULL
            WHERE User_ID = @User_ID";

        return await _db.ExecuteAsync(sql, new { User_ID = userId });
    }
}

/// <summary>
/// Repository for Permission and Role-related operations.
/// </summary>
public interface IPermissionRepository
{
    Task<List<Permission>> GetPermissionsForRoleAsync(int roleId, int? committeeId = null);
    Task<IEnumerable<Permission>> GetAllPermissionsAsync();
    Task<IEnumerable<Role>> GetAllRolesAsync();
    Task<int> AssignPermissionToRoleAsync(int roleId, int permissionId, int? committeeId = null);
    Task<int> RemovePermissionFromRoleAsync(int roleId, int permissionId);
}

public class PermissionRepository : IPermissionRepository
{
    private readonly DbContext _db;

    public PermissionRepository(DbContext db)
    {
        _db = db;
    }

    public async Task<List<Permission>> GetPermissionsForRoleAsync(int roleId, int? committeeId = null)
    {
        string sql;
        object parameters;

        if (committeeId.HasValue)
        {
            // Get both global permissions and committee-scoped permissions
            sql = @"
                SELECT DISTINCT p.* 
                FROM PERMISSION p
                INNER JOIN ROLE_PERMISSION rp ON p.Permission_ID = rp.Permission_ID
                WHERE rp.Role_ID = @RoleId AND (rp.Committee_ID IS NULL OR rp.Committee_ID = @CommitteeId)";
            
            parameters = new { RoleId = roleId, CommitteeId = committeeId.Value };
        }
        else
        {
            sql = @"
                SELECT p.* 
                FROM PERMISSION p
                INNER JOIN ROLE_PERMISSION rp ON p.Permission_ID = rp.Permission_ID
                WHERE rp.Role_ID = @RoleId AND rp.Committee_ID IS NULL";
            
            parameters = new { RoleId = roleId };
        }

        var results = await _db.QueryAsync<Permission>(sql, parameters);
        return results.ToList();
    }

    public async Task<IEnumerable<Permission>> GetAllPermissionsAsync()
    {
        const string sql = "SELECT * FROM PERMISSION ORDER BY Resource, Action";
        return await _db.QueryAsync<Permission>(sql);
    }

    public async Task<IEnumerable<Role>> GetAllRolesAsync()
    {
        const string sql = "SELECT * FROM ROLE ORDER BY Title";
        return await _db.QueryAsync<Role>(sql);
    }

    public async Task<int> AssignPermissionToRoleAsync(int roleId, int permissionId, int? committeeId = null)
    {
        const string sql = @"
            INSERT INTO ROLE_PERMISSION (Role_ID, Permission_ID, Committee_ID)
            VALUES (@RoleId, @PermissionId, @CommitteeId)
            ON DUPLICATE KEY UPDATE Committee_ID = @CommitteeId";

        return await _db.ExecuteAsync(sql, new { RoleId = roleId, PermissionId = permissionId, CommitteeId = (object?)committeeId ?? DBNull.Value });
    }

    public async Task<int> RemovePermissionFromRoleAsync(int roleId, int permissionId)
    {
        const string sql = @"
            DELETE FROM ROLE_PERMISSION 
            WHERE Role_ID = @RoleId AND Permission_ID = @PermissionId";

        return await _db.ExecuteAsync(sql, new { RoleId = roleId, PermissionId = permissionId });
    }
}
