using BYTeLog.Core.Database;
using BYTeLog.Core.Models;
using BYTeLog.Core.Repositories;
using BYTeLog.Core.Security;
using Dapper;

namespace BYTeLog.Core.Services;

/// <summary>
/// Authentication service for login, logout, and account recovery.
/// </summary>
public class AuthService
{
    private readonly DbContext _db;
    private readonly IUserRepository _userRepository;
    private readonly IStudentRepository _studentRepository;
    private readonly IPermissionRepository _permissionRepository;

    public AuthService(DbContext db, IUserRepository userRepository, IStudentRepository studentRepository, IPermissionRepository permissionRepository)
    {
        _db = db;
        _userRepository = userRepository;
        _studentRepository = studentRepository;
        _permissionRepository = permissionRepository;
    }

    /// <summary>
    /// Attempts to log in a user with username and password.
    /// Returns (success, errorMessage).
    /// </summary>
    public async Task<(bool Success, string? ErrorMessage)> LoginAsync(string username, string password)
    {
        var user = await _userRepository.GetByUsernameAsync(username);

        if (user == null)
        {
            return (false, "Invalid username or password.");
        }

        // Check if account is locked
        if (user.LoginLockedUntil.HasValue && user.LoginLockedUntil.Value > DateTime.Now)
        {
            var remainingMinutes = (int)(user.LoginLockedUntil.Value - DateTime.Now).TotalMinutes + 1;
            return (false, $"Account is locked. Try again in {remainingMinutes} minute(s).");
        }

        // Verify password
        if (!PasswordHelper.VerifyPassword(password, user.PasswordHash))
        {
            // Increment failed attempts
            var newAttempts = user.LoginFailedAttempts + 1;
            DateTime? lockedUntil = null;

            if (newAttempts >= 5)
            {
                lockedUntil = DateTime.Now.AddMinutes(15);
                await _userRepository.UpdateLoginAttemptsAsync(user.User_ID, newAttempts, lockedUntil);
                return (false, "Too many failed attempts. Account locked for 15 minutes.");
            }

            await _userRepository.UpdateLoginAttemptsAsync(user.User_ID, newAttempts, lockedUntil);
            return (false, "Invalid username or password.");
        }

        // Get student record
        var student = await _studentRepository.GetByIdAsync(user.Student_ID);
        if (student == null)
        {
            return (false, "Student record not found. Contact administrator.");
        }

        // Get role
        var role = new Role { Role_ID = user.Role_ID, Title = user.RoleTitle };

        // Get permissions
        var permissions = await _permissionRepository.GetPermissionsForRoleAsync(role.Role_ID);

        // Set session
        SessionContext.Instance.SetUser(user, student, role, permissions);

        // Update last login
        const string updateSql = "UPDATE USER SET LastLogin = @LastLogin WHERE User_ID = @User_ID";
        await _db.ExecuteAsync(updateSql, new { LastLogin = DateTime.Now, User_ID = user.User_ID });

        // Reset failed attempts on successful login
        await _userRepository.UpdateLoginAttemptsAsync(user.User_ID, 0, null);

        return (true, null);
    }

    /// <summary>
    /// Logs out the current user.
    /// </summary>
    public void Logout()
    {
        SessionContext.Instance.Logout();
    }

    /// <summary>
    /// Initiates account recovery with email and PIN.
    /// </summary>
    public async Task<(bool Success, string? ErrorMessage)> RequestRecoveryAsync(string email, string pin)
    {
        var student = await _studentRepository.GetByEmailAsync(email);
        if (student == null)
        {
            return (false, "No account found with that email address.");
        }

        var user = await _userRepository.GetByStudentIdAsync(student.Student_ID);
        if (user == null)
        {
            return (false, "No user account linked to this student.");
        }

        // Check if recovery is locked
        if (user.RecoveryLockedUntil.HasValue && user.RecoveryLockedUntil.Value > DateTime.Now)
        {
            var remainingMinutes = (int)(user.RecoveryLockedUntil.Value - DateTime.Now).TotalMinutes + 1;
            return (false, $"Recovery is locked. Try again in {remainingMinutes} minute(s).");
        }

        // Verify PIN
        if (!PasswordHelper.VerifyPin(pin, user.RecoveryPinHash))
        {
            var newAttempts = user.RecoveryFailedAttempts + 1;
            DateTime? lockedUntil = null;

            if (newAttempts >= 5)
            {
                lockedUntil = DateTime.Now.AddMinutes(15);
                // Note: Would need to add RecoveryFailedAttempts update to repository
            }

            return (false, "Invalid recovery PIN.");
        }

        // Store temporary recovery token in session or cache
        // For simplicity, we'll just return success and let the UI handle the password reset
        return (true, null);
    }

    /// <summary>
    /// Resets a user's password after successful recovery.
    /// </summary>
    public async Task<bool> ResetPasswordAsync(int userId, string newPassword)
    {
        var hashedPassword = PasswordHelper.HashPassword(newPassword);
        await _userRepository.ResetPasswordAsync(userId, hashedPassword);
        return true;
    }
}

/// <summary>
/// Service for managing students.
/// </summary>
public class StudentService
{
    private readonly IStudentRepository _studentRepository;

    public StudentService(IStudentRepository studentRepository)
    {
        _studentRepository = studentRepository;
    }

    public async Task<IEnumerable<Student>> GetAllStudentsAsync()
    {
        PermissionChecker.RequirePermission("students:view");
        return await _studentRepository.GetAllAsync();
    }

    public async Task<Student?> GetStudentByIdAsync(int id)
    {
        PermissionChecker.RequirePermission("students:view");
        return await _studentRepository.GetByIdAsync(id);
    }

    public async Task<IEnumerable<Student>> SearchStudentsAsync(string searchTerm, int? yearLevel = null, char? section = null, string? status = null)
    {
        PermissionChecker.RequirePermission("students:view");
        return await _studentRepository.SearchAsync(searchTerm, yearLevel, section, status);
    }

    public async Task<int> CreateStudentAsync(Student student)
    {
        PermissionChecker.RequirePermission("students:create");

        // Validate student ID format (should be 9 digits)
        if (student.Student_ID.ToString().Length != 9)
        {
            throw new ArgumentException("Student ID must be 9 digits.");
        }

        // Check for duplicate email
        var existing = await _studentRepository.GetByEmailAsync(student.Email);
        if (existing != null && existing.Student_ID != student.Student_ID)
        {
            throw new InvalidOperationException("A student with this email already exists.");
        }

        student.DateRegistered = DateTime.Now;
        return await _studentRepository.CreateAsync(student);
    }

    public async Task<int> UpdateStudentAsync(Student student)
    {
        PermissionChecker.RequirePermission("students:edit");
        return await _studentRepository.UpdateAsync(student);
    }

    public async Task<int> ArchiveStudentAsync(int studentId, string reason)
    {
        PermissionChecker.RequirePermission("students:archive");
        return await _studentRepository.ArchiveAsync(studentId, reason);
    }

    public async Task<int> RestoreStudentAsync(int studentId)
    {
        PermissionChecker.RequirePermission("students:edit");
        return await _studentRepository.RestoreAsync(studentId);
    }
}

/// <summary>
/// Service for managing dashboard data and KPIs.
/// </summary>
public class DashboardService
{
    private readonly DbContext _db;

    public DashboardService(DbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// Gets the total count of active members.
    /// </summary>
    public async Task<int> GetActiveMemberCountAsync()
    {
        const string sql = @"
            SELECT COUNT(*) FROM STUDENT 
            WHERE Status IN ('Enrolled', 'Active')";
        
        return await _db.QueryFirstOrDefaultAsync<int>(sql);
    }

    /// <summary>
    /// Gets the membership compliance rate for the current term.
    /// </summary>
    public async Task<decimal> GetMembershipComplianceRateAsync(int termId)
    {
        const string sql = @"
            SELECT 
                CAST(SUM(CASE WHEN Status = 'Active' THEN 1 ELSE 0 END) AS DECIMAL(10,2)) * 100 / COUNT(*)
            FROM MEMBERSHIP
            WHERE Term_ID = @TermId";

        return await _db.QueryFirstOrDefaultAsync<decimal>(sql, new { TermId = termId });
    }

    /// <summary>
    /// Gets the count of pending penalties.
    /// </summary>
    public async Task<int> GetPendingPenaltiesCountAsync()
    {
        const string sql = @"
            SELECT COUNT(*) FROM PENALTY 
            WHERE Status IN ('Unpaid', 'Partial')";

        return await _db.QueryFirstOrDefaultAsync<int>(sql);
    }

    /// <summary>
    /// Gets the count of upcoming activities.
    /// </summary>
    public async Task<int> GetUpcomingActivitiesCountAsync()
    {
        const string sql = @"
            SELECT COUNT(*) FROM ACTIVITY 
            WHERE DateToStart > NOW() AND IsOpen = 1";

        return await _db.QueryFirstOrDefaultAsync<int>(sql);
    }

    /// <summary>
    /// Gets membership status distribution for pie chart.
    /// </summary>
    public async Task<IEnumerable<(string Status, int Count)>> GetMembershipDistributionAsync(int termId)
    {
        const string sql = @"
            SELECT Status, COUNT(*) as Count
            FROM MEMBERSHIP
            WHERE Term_ID = @TermId
            GROUP BY Status";

        return await _db.QueryAsync<(string Status, int Count)>(sql, new { TermId = termId });
    }

    /// <summary>
    /// Gets penalty payment status breakdown.
    /// </summary>
    public async Task<IEnumerable<(string Status, int Count)>> GetPenaltyStatusBreakdownAsync()
    {
        const string sql = @"
            SELECT Status, COUNT(*) as Count
            FROM PENALTY
            GROUP BY Status";

        return await _db.QueryAsync<(string Status, int Count)>(sql);
    }

    /// <summary>
    /// Gets recent payments for the dashboard feed.
    /// </summary>
    public async Task<IEnumerable<Payment>> GetRecentPaymentsAsync(int limit = 10)
    {
        const string sql = @"
            SELECT p.*, s.FirstName, s.LastName, c.FirstName as CollectorFirst, c.LastName as CollectorLast
            FROM PAYMENT p
            INNER JOIN STUDENT s ON p.Student_ID = s.Student_ID
            INNER JOIN STUDENT c ON p.Collector_ID = c.Student_ID
            ORDER BY p.DatePaid DESC
            LIMIT @Limit";

        return await _db.QueryAsync<Payment>(sql, new { Limit = limit });
    }
}
