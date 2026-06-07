using BYTeLog.Core.Models;

namespace BYTeLog.Core.Security;

/// <summary>
/// Session context - holds the currently logged-in user's information.
/// Singleton accessible application-wide.
/// </summary>
public sealed class SessionContext
{
    private static readonly object Lock = new();
    private static SessionContext? _instance;

    public static SessionContext Instance
    {
        get
        {
            if (_instance == null)
            {
                lock (Lock)
                {
                    _instance ??= new SessionContext();
                }
            }
            return _instance;
        }
    }

    private SessionContext() { }

    /// <summary>
    /// Currently logged-in user.
    /// </summary>
    public User? CurrentUser { get; private set; }

    /// <summary>
    /// Current user's student record.
    /// </summary>
    public Student? CurrentStudent { get; private set; }

    /// <summary>
    /// Current user's role.
    /// </summary>
    public Role? CurrentRole { get; private set; }

    /// <summary>
    /// List of permissions for the current user's role.
    /// </summary>
    public List<Permission> Permissions { get; private set; } = new();

    /// <summary>
    /// Committee scope (if permission is committee-specific).
    /// </summary>
    public int? CommitteeScope { get; private set; }

    /// <summary>
    /// Active academic term.
    /// </summary>
    public Term? ActiveTerm { get; set; }

    /// <summary>
    /// Whether a user is currently logged in.
    /// </summary>
    public bool IsLoggedIn => CurrentUser != null;

    /// <summary>
    /// Sets the session with user data after successful login.
    /// </summary>
    public void SetUser(User user, Student student, Role role, List<Permission> permissions, int? committeeScope = null)
    {
        CurrentUser = user;
        CurrentStudent = student;
        CurrentRole = role;
        Permissions = permissions;
        CommitteeScope = committeeScope;
    }

    /// <summary>
    /// Checks if the current user has a specific permission.
    /// </summary>
    public bool HasPermission(string permissionName)
    {
        return Permissions.Any(p => p.Name == permissionName);
    }

    /// <summary>
    /// Checks if the current user has any permission for a resource.
    /// </summary>
    public bool HasAnyPermissionForResource(string resource)
    {
        return Permissions.Any(p => p.Resource.Equals(resource, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Clears the session (logout).
    /// </summary>
    public void Logout()
    {
        CurrentUser = null;
        CurrentStudent = null;
        CurrentRole = null;
        Permissions.Clear();
        CommitteeScope = null;
    }

    /// <summary>
    /// Resets the singleton instance.
    /// </summary>
    public static void Reset()
    {
        lock (Lock)
        {
            _instance = null;
        }
    }
}

/// <summary>
/// RBAC permission checker and helper.
/// </summary>
public static class PermissionChecker
{
    /// <summary>
    /// Throws UnauthorizedAccessException if the user doesn't have the permission.
    /// </summary>
    public static void RequirePermission(string permissionName)
    {
        if (!SessionContext.Instance.HasPermission(permissionName))
        {
            throw new UnauthorizedAccessException($"Permission '{permissionName}' is required.");
        }
    }

    /// <summary>
    /// Returns true if the user has all specified permissions.
    /// </summary>
    public static bool HasAllPermissions(params string[] permissionNames)
    {
        var session = SessionContext.Instance;
        return permissionNames.All(session.HasPermission);
    }

    /// <summary>
    /// Returns true if the user has at least one of the specified permissions.
    /// </summary>
    public static bool HasAnyPermission(params string[] permissionNames)
    {
        var session = SessionContext.Instance;
        return permissionNames.Any(session.HasPermission);
    }
}

/// <summary>
/// Password hashing helper using BCrypt.
/// </summary>
public static class PasswordHelper
{
    /// <summary>
    /// Hashes a password using BCrypt.
    /// </summary>
    public static string HashPassword(string password)
    {
        return BCrypt.Net.BCrypt.HashPassword(password);
    }

    /// <summary>
    /// Verifies a password against a hash.
    /// </summary>
    public static bool VerifyPassword(string password, string hash)
    {
        try
        {
            return BCrypt.Net.BCrypt.Verify(password, hash);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Generates a recovery PIN hash.
    /// </summary>
    public static string HashPin(string pin)
    {
        // PINs are typically 4-6 digits, we'll hash them the same way
        return HashPassword(pin);
    }

    /// <summary>
    /// Verifies a recovery PIN.
    /// </summary>
    public static bool VerifyPin(string pin, string hash)
    {
        return VerifyPassword(pin, hash);
    }
}
