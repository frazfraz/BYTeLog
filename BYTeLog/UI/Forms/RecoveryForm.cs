using MaterialSkin.Controls;
using BYTeLog.UI.Theme;

namespace BYTeLog.UI.Forms;

/// <summary>
/// Recovery form for password reset via email and PIN.
/// </summary>
public partial class RecoveryForm : MaterialForm
{
    public RecoveryForm()
    {
        InitializeComponent();
        MaterialTheme.ApplyToForm(this);
    }

    private void InitializeComponent()
    {
        SuspendLayout();

        Name = "RecoveryForm";
        Text = "Account Recovery";
        ClientSize = new Size(500, 400);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterParent;

        // Title
        var titleLabel = new Label
        {
            Text = "Recover Your Account",
            Font = FontLoader.CreateDisplayFont(20, FontStyle.Bold),
            ForeColor = ByteColors.TextPrimary,
            AutoSize = true,
            Location = new Point(30, 30)
        };

        // Email textbox
        var emailTextBox = new MaterialTextBox2
        {
            Name = "txtEmail",
            Hint = "Registered Email",
            Font = FontLoader.CreateBodyFont(12),
            Location = new Point(30, 90),
            Width = 440,
            LeadingIcon = FontAwesome.Sharp.IconChar.Envelope
        };

        // PIN textbox
        var pinTextBox = new MaterialTextBox2
        {
            Name = "txtPin",
            Hint = "Recovery PIN",
            Font = FontLoader.CreateBodyFont(12),
            Location = new Point(30, 160),
            Width = 440,
            LeadingIcon = FontAwesome.Sharp.IconChar.Key,
            UseSystemPasswordChar = true,
            MaxLength = 6
        };

        // Submit button
        var submitButton = new MaterialButton
        {
            Name = "btnSubmit",
            Text = "VERIFY",
            Font = FontLoader.CreateBodyFont(12, FontStyle.Bold),
            Location = new Point(30, 230),
            Width = 440,
            Height = 45,
            Type = MaterialButton.MaterialButtonType.Contained
        };
        submitButton.Click += BtnSubmit_Click;

        // Cancel button
        var cancelButton = new MaterialButton
        {
            Name = "btnCancel",
            Text = "CANCEL",
            Font = FontLoader.CreateBodyFont(11),
            Location = new Point(30, 290),
            Width = 440,
            Height = 40,
            Type = MaterialButton.MaterialButtonType.Outlined,
            ForegroundColor = ByteColors.TextSecondary
        };
        cancelButton.Click += (s, e) => Close();

        // Error label
        var errorLabel = new Label
        {
            Name = "lblError",
            Font = FontLoader.CreateBodyFont(10),
            ForeColor = ByteColors.Danger,
            AutoSize = true,
            Location = new Point(30, 340),
            Visible = false
        };

        Controls.Add(errorLabel);
        Controls.Add(cancelButton);
        Controls.Add(submitButton);
        Controls.Add(pinTextBox);
        Controls.Add(emailTextBox);
        Controls.Add(titleLabel);

        ResumeLayout(false);
    }

    private async void BtnSubmit_Click(object? sender, EventArgs e)
    {
        var txtEmail = Controls.Find("txtEmail", true).FirstOrDefault() as MaterialTextBox2;
        var txtPin = Controls.Find("txtPin", true).FirstOrDefault() as MaterialTextBox2;
        var lblError = Controls.Find("lblError", true).FirstOrDefault() as Label;

        if (txtEmail == null || txtPin == null || lblError == null)
            return;

        var email = txtEmail.Text.Trim();
        var pin = txtPin.Text.Trim();

        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(pin))
        {
            lblError.Text = "Please enter both email and PIN.";
            lblError.Visible = true;
            return;
        }

        var authService = new Core.Services.AuthService(
            Core.Database.DbContext.Instance,
            new Core.Repositories.UserRepository(Core.Database.DbContext.Instance),
            new Core.Repositories.StudentRepository(Core.Database.DbContext.Instance),
            new Core.Repositories.PermissionRepository(Core.Database.DbContext.Instance));

        var (success, errorMessage) = await authService.RequestRecoveryAsync(email, pin);

        if (success)
        {
            // Show password reset dialog
            var student = await new Core.Repositories.StudentRepository(Core.Database.DbContext.Instance)
                .GetByEmailAsync(email);
            
            if (student != null)
            {
                var user = await new Core.Repositories.UserRepository(Core.Database.DbContext.Instance)
                    .GetByStudentIdAsync(student.Student_ID);
                
                if (user != null)
                {
                    var resetDialog = new PasswordResetForm(user.User_ID);
                    if (resetDialog.ShowDialog(this) == DialogResult.OK)
                    {
                        MessageBox.Show(
                            "Password has been reset successfully. You can now log in with your new password.",
                            "Password Reset Successful",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Information);
                        Close();
                    }
                }
            }
        }
        else
        {
            lblError.Text = errorMessage ?? "Recovery failed.";
            lblError.Visible = true;
        }
    }
}

/// <summary>
/// Password reset dialog shown after successful PIN verification.
/// </summary>
public partial class PasswordResetForm : MaterialForm
{
    private readonly int _userId;

    public PasswordResetForm(int userId)
    {
        _userId = userId;
        InitializeComponent();
        MaterialTheme.ApplyToForm(this);
    }

    private void InitializeComponent()
    {
        SuspendLayout();

        Name = "PasswordResetForm";
        Text = "Set New Password";
        ClientSize = new Size(450, 350);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterParent;

        // New password textbox
        var newPasswordBox = new MaterialTextBox2
        {
            Name = "txtNewPassword",
            Hint = "New Password",
            Font = FontLoader.CreateBodyFont(12),
            Location = new Point(30, 50),
            Width = 390,
            LeadingIcon = FontAwesome.Sharp.IconChar.Lock,
            UseSystemPasswordChar = true
        };

        // Confirm password textbox
        var confirmPasswordBox = new MaterialTextBox2
        {
            Name = "txtConfirmPassword",
            Hint = "Confirm Password",
            Font = FontLoader.CreateBodyFont(12),
            Location = new Point(30, 120),
            Width = 390,
            LeadingIcon = FontAwesome.Sharp.IconChar.Lock,
            UseSystemPasswordChar = true
        };

        // Save button
        var saveButton = new MaterialButton
        {
            Name = "btnSave",
            Text = "SAVE NEW PASSWORD",
            Font = FontLoader.CreateBodyFont(12, FontStyle.Bold),
            Location = new Point(30, 190),
            Width = 390,
            Height = 45,
            Type = MaterialButton.MaterialButtonType.Contained
        };
        saveButton.Click += (s, e) =>
        {
            if (newPasswordBox.Text != confirmPasswordBox.Text)
            {
                MessageBox.Show("Passwords do not match.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (newPasswordBox.Text.Length < 6)
            {
                MessageBox.Show("Password must be at least 6 characters.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DialogResult = DialogResult.OK;
        };

        // Cancel button
        var cancelButton = new MaterialButton
        {
            Name = "btnCancel",
            Text = "CANCEL",
            Font = FontLoader.CreateBodyFont(11),
            Location = new Point(30, 250),
            Width = 390,
            Height = 40,
            Type = MaterialButton.MaterialButtonType.Outlined,
            ForegroundColor = ByteColors.TextSecondary
        };
        cancelButton.Click += (s, e) => DialogResult = DialogResult.Cancel;

        Controls.Add(cancelButton);
        Controls.Add(saveButton);
        Controls.Add(confirmPasswordBox);
        Controls.Add(newPasswordBox);

        ResumeLayout(false);
    }

    public string NewPassword => 
        (Controls.Find("txtNewPassword", true).FirstOrDefault() as MaterialTextBox2)?.Text ?? "";
}
