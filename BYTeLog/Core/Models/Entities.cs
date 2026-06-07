namespace BYTeLog.Core.Models;

/// <summary>
/// Student model - represents a student in the organization.
/// </summary>
public class Student
{
    public int Student_ID { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? MiddleName { get; set; }
    public string? ExtensionName { get; set; }
    public DateTime Birthdate { get; set; }
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public int YearLevel { get; set; }
    public char Section { get; set; }
    public string Status { get; set; } = "Enrolled"; // Enrolled, Transferred, Shifted, Withdrawn, Graduated
    public string? PhotoPath { get; set; }
    public DateTime DateRegistered { get; set; }

    public string FullName => $"{FirstName} {LastName}{(ExtensionName != null ? $", {ExtensionName}" : "")}";
    public string YearAndSection => $"Year {YearLevel} - Section {Section}";
}

/// <summary>
/// User account model - for system authentication.
/// </summary>
public class User
{
    public int User_ID { get; set; }
    public int Student_ID { get; set; }
    public string Username { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string RecoveryPinHash { get; set; } = string.Empty;
    public int LoginFailedAttempts { get; set; }
    public DateTime? LoginLockedUntil { get; set; }
    public int RecoveryFailedAttempts { get; set; }
    public DateTime? RecoveryLockedUntil { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime LastLogin { get; set; }

    // Navigation properties (not mapped directly)
    public Student? Student { get; set; }
    public int Role_ID { get; set; }
    public string RoleTitle { get; set; } = string.Empty;
}

/// <summary>
/// Role model - defines user roles in the organization.
/// </summary>
public class Role
{
    public int Role_ID { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}

/// <summary>
/// Permission model - defines granular permissions.
/// </summary>
public class Permission
{
    public int Permission_ID { get; set; }
    public string Resource { get; set; } = string.Empty; // e.g., "students", "payments"
    public string Action { get; set; } = string.Empty;   // e.g., "view", "create", "edit"
    public string Description { get; set; } = string.Empty;

    public string Name => $"{Resource}:{Action}";
}

/// <summary>
/// Term model - academic terms (year range + semester).
/// </summary>
public class Term
{
    public int Term_ID { get; set; }
    public int YearStart { get; set; }
    public int YearEnd { get; set; }
    public string Semester { get; set; } = string.Empty; // "1st Sem", "2nd Sem", "Summer"

    public string DisplayName => $"{YearStart}-{YearEnd} {Semester}";
}

/// <summary>
/// Committee model - organizational committees.
/// </summary>
public class Committee
{
    public int Committee_ID { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}

/// <summary>
/// Officer model - students holding officer positions.
/// </summary>
public class Officer
{
    public int Officer_ID { get; set; }
    public int Student_ID { get; set; }
    public int Committee_ID { get; set; }
    public int Term_ID { get; set; }
    public string Position { get; set; } = string.Empty;
    public DateTime DateAppointed { get; set; }
    public DateTime DateToEnd { get; set; }

    // Navigation
    public Student? Student { get; set; }
    public Committee? Committee { get; set; }
    public Term? Term { get; set; }
}

/// <summary>
/// Activity model - organization events and activities.
/// </summary>
public class Activity
{
    public int Activity_ID { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public string Duration { get; set; } = string.Empty; // "Short" or "Long"
    public int Term_ID { get; set; }
    public DateTime DateToStart { get; set; }
    public DateTime DateToEnd { get; set; }
    public string? Description { get; set; }
    public bool IsOpen { get; set; } = true;

    // Computed status
    public string Status
    {
        get
        {
            var now = DateTime.Now;
            if (now < DateToStart) return "Upcoming";
            if (now > DateToEnd) return "Past";
            return "Ongoing";
        }
    }
}

/// <summary>
/// Checkpoint model - time-based checkpoints within an activity.
/// </summary>
public class Checkpoint
{
    public int Checkpoint_ID { get; set; }
    public int Activity_ID { get; set; }
    public DateTime TimeToStart { get; set; }
    public DateTime TimeToEnd { get; set; }

    // Navigation
    public Activity? Activity { get; set; }
}

/// <summary>
/// Attendance model - student attendance at checkpoints.
/// </summary>
public class Attendance
{
    public int Attendance_ID { get; set; }
    public int Checkpoint_ID { get; set; }
    public int Student_ID { get; set; }
    public string Status { get; set; } = "Absent"; // Present, Late, Absent
    public DateTime? TimeStamped { get; set; }
    public string? Notes { get; set; }

    // Navigation
    public Student? Student { get; set; }
    public Checkpoint? Checkpoint { get; set; }
}

/// <summary>
/// Membership policy model - fee policies per term.
/// </summary>
public class MembershipPolicy
{
    public int Policy_ID { get; set; }
    public int Term_ID { get; set; }
    public decimal Fee { get; set; }

    // Navigation
    public Term? Term { get; set; }
}

/// <summary>
/// Membership model - student membership records per term.
/// </summary>
public class Membership
{
    public int Membership_ID { get; set; }
    public int Student_ID { get; set; }
    public int Term_ID { get; set; }
    public int Policy_ID { get; set; }
    public decimal Balance { get; set; }
    public string Status { get; set; } = "Pending"; // Pending, Active, Inactive
    public DateTime DateJoined { get; set; }
    public DateTime DateToEnd { get; set; }

    // Navigation
    public Student? Student { get; set; }
    public Term? Term { get; set; }
    public MembershipPolicy? Policy { get; set; }

    // Computed
    public decimal BalanceRemaining => Policy?.Fee ?? 0 - Balance;
}

/// <summary>
/// Penalty policy model - fine policies per term, role, and duration.
/// </summary>
public class PenaltyPolicy
{
    public int Policy_ID { get; set; }
    public int Term_ID { get; set; }
    public int Role_ID { get; set; }
    public string Duration { get; set; } = string.Empty; // Short, Long
    public decimal Fine { get; set; }

    // Navigation
    public Term? Term { get; set; }
    public Role? Role { get; set; }
}

/// <summary>
/// Penalty model - individual student penalties.
/// </summary>
public class Penalty
{
    public int Penalty_ID { get; set; }
    public int Student_ID { get; set; }
    public int Policy_ID { get; set; }
    public decimal Balance { get; set; }
    public string Status { get; set; } = "Unpaid"; // Unpaid, Partial, Paid, Excused
    public DateTime DatePenalized { get; set; }
    public string? ExcuseReason { get; set; }
    public int? ExcusedBy { get; set; }

    // Navigation
    public Student? Student { get; set; }
    public PenaltyPolicy? Policy { get; set; }

    // Computed
    public decimal BalanceRemaining => (Policy?.Fine ?? 0) - Balance;
}

/// <summary>
/// Payment method enumeration.
/// </summary>
public enum PaymentMethod
{
    Cash = 0,
    Digital = 1
}

/// <summary>
/// Payment model - payment transactions.
/// </summary>
public class Payment
{
    public int Payment_ID { get; set; }
    public int Student_ID { get; set; }
    public int Collector_ID { get; set; }
    public decimal Amount { get; set; }
    public string Method { get; set; } = "Cash"; // Cash, Digital
    public string Remarks { get; set; } = string.Empty;
    public DateTime DatePaid { get; set; } = DateTime.Now;

    // Navigation
    public Student? Student { get; set; }
    public Student? Collector { get; set; }
}

/// <summary>
/// Membership payment junction model.
/// </summary>
public class MembershipPayment
{
    public int MembershipPayment_ID { get; set; }
    public int Payment_ID { get; set; }
    public int Membership_ID { get; set; }

    // Navigation
    public Payment? Payment { get; set; }
    public Membership? Membership { get; set; }
}

/// <summary>
/// Penalty payment junction model.
/// </summary>
public class PenaltyPayment
{
    public int PenaltyPayment_ID { get; set; }
    public int Payment_ID { get; set; }
    public int Penalty_ID { get; set; }

    // Navigation
    public Payment? Payment { get; set; }
    public Penalty? Penalty { get; set; }
}

/// <summary>
/// Clearance model - end-of-term clearance records.
/// </summary>
public class Clearance
{
    public int Clearance_ID { get; set; }
    public int Student_ID { get; set; }
    public int Term_ID { get; set; }
    public string MembershipStatus { get; set; } = "NonCompliant"; // Compliant, NonCompliant
    public string PenaltyStatus { get; set; } = "NonCompliant";   // Compliant, NonCompliant
    public string ClearanceStatus { get; set; } = "NotCleared";    // Cleared, NotCleared
    public DateTime DateIssued { get; set; }
    public string? OverrideReason { get; set; }
    public int? OverriddenBy { get; set; }
    public DateTime? DateOverridden { get; set; }

    // Navigation
    public Student? Student { get; set; }
    public Term? Term { get; set; }
}

/// <summary>
/// Archive model - soft-deleted/archived student records.
/// </summary>
public class Archive
{
    public int Archive_ID { get; set; }
    public int Student_ID { get; set; }
    public string Reason { get; set; } = string.Empty; // Transferred, Shifted, Withdrawn, Graduated, DataPurge
    public DateTime DateArchived { get; set; }
    public DateTime DateToExpire { get; set; }

    // Navigation
    public Student? Student { get; set; }

    // Computed
    public bool IsExpired => DateTime.Now > DateToExpire;
}

/// <summary>
/// Audit log model - tracks all significant actions.
/// </summary>
public class AuditLog
{
    public int Log_ID { get; set; }
    public int User_ID { get; set; }
    public string Action { get; set; } = string.Empty;
    public string? TableAffected { get; set; }
    public int? RecordID { get; set; }
    public string? OldValue { get; set; }
    public string? NewValue { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.Now;

    // Navigation
    public User? User { get; set; }
}

/// <summary>
/// Notification model - user notifications.
/// </summary>
public class Notification
{
    public int Notification_ID { get; set; }
    public int User_ID { get; set; }
    public string Message { get; set; } = string.Empty;
    public bool IsRead { get; set; }
    public DateTime DateCreated { get; set; } = DateTime.Now;

    // Navigation
    public User? User { get; set; }
}

/// <summary>
/// App setting model - application-level settings.
/// </summary>
public class AppSetting
{
    public int Setting_ID { get; set; }
    public string SettingKey { get; set; } = string.Empty;
    public string? SettingValue { get; set; }
    public string? Description { get; set; }
}
