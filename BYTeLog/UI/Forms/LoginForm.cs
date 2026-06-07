using MaterialSkin.Controls;
using BYTeLog.UI.Theme;

namespace BYTeLog.UI.Forms;

/// <summary>
/// Login form for BYTeLog application.
/// </summary>
public partial class LoginForm : MaterialForm
{
    private readonly AuthService _authService;
    private int _loginAttempts = 0;
    private Timer? _lockCountdownTimer;

    public LoginForm()
    {
        _authService = new AuthService(
            Core.Database.DbContext.Instance,
            new Core.Repositories.UserRepository(Core.Database.DbContext.Instance),
            new Core.Repositories.StudentRepository(Core.Database.DbContext.Instance),
            new Core.Repositories.PermissionRepository(Core.Database.DbContext.Instance));

        InitializeComponent();
        InitializeCustomStyles();
    }

    private void InitializeComponent()
    {
        SuspendLayout();

        // Form settings
        Name = "LoginForm";
        Text = "BYTeLog - Login";
        ClientSize = new Size(900, 550);
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        Movable = false;

        // Left panel (branded)
        var leftPanel = new Panel
        {
            Dock = DockStyle.Left,
            Width = 450,
            BackColor = ByteColors.Primary
        };

        var logoLabel = new Label
        {
            Text = "BYTeLog",
            Font = FontLoader.CreateDisplayFont(48, FontStyle.Bold),
            ForeColor = Color.White,
            AutoSize = false,
            TextAlign = ContentAlignment.MiddleCenter,
            Dock = DockStyle.Top,
            Height = 80,
            Top = 150
        };

        var taglineLabel = new Label
        {
            Text = "BYTe Membership and Fee Tracker",
            Font = FontLoader.CreateBodyFont(14),
            ForeColor = Color.FromArgb(200, 255, 255, 255),
            AutoSize = false,
            TextAlign = ContentAlignment.MiddleCenter,
            Dock = DockStyle.Top,
            Height = 40,
            Top = 230
        };

        leftPanel.Controls.Add(taglineLabel);
        leftPanel.Controls.Add(logoLabel);

        // Right panel (login form)
        var rightPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = ByteColors.Surface,
            Padding = new Padding(60, 40, 60, 40)
        };

        // Welcome label
        var welcomeLabel = new Label
        {
            Text = "Welcome Back",
            Font = FontLoader.CreateDisplayFont(28, FontStyle.Bold),
            ForeColor = ByteColors.TextPrimary,
            AutoSize = true,
            Location = new Point(0, 20)
        };

        // Username textbox
        var usernameTextBox = new MaterialTextBox2
        {
            Name = "txtUsername",
            Hint = "Username",
            Font = FontLoader.CreateBodyFont(12),
            Location = new Point(0, 100),
            Width = 280,
            LeadingIcon = FontAwesome.Sharp.IconChar.User,
            EndIconType = MaterialTextBox2.EndIconType.TrailingIcon
        };

        // Password textbox
        var passwordTextBox = new MaterialTextBox2
        {
            Name = "txtPassword",
            Hint = "Password",
            Font = FontLoader.CreateBodyFont(12),
            Location = new Point(0, 170),
            Width = 280,
            LeadingIcon = FontAwesome.Sharp.IconChar.Lock,
            UseSystemPasswordChar = true,
            EndIconType = MaterialTextBox2.EndIconType.TrailingIcon
        };

        // Show/hide password button
        var togglePasswordBtn = new MaterialButton
        {
            Name = "btnTogglePassword",
            Text = "",
            IconType = MaterialButton.MaterialIconContentType.Icon,
            Icon = FontAwesome.Sharp.IconChar.Eye,
            Size = new Size(40, 36),
            Location = new Point(240, 170),
            Tag = passwordTextBox
        };
        togglePasswordBtn.Click += TogglePassword_Click;

        // Login button
        var loginButton = new MaterialButton
        {
            Name = "btnLogin",
            Text = "LOGIN",
            Font = FontLoader.CreateBodyFont(12, FontStyle.Bold),
            Location = new Point(0, 240),
            Width = 280,
            Height = 50,
            Type = MaterialButton.MaterialButtonType.Contained
        };
        loginButton.Click += BtnLogin_Click;

        // Forgot PIN link
        var forgotPinLink = new LinkLabel
        {
            Text = "Forgot PIN / Recovery",
            Font = FontLoader.CreateBodyFont(10),
            LinkColor = ByteColors.Accent,
            ActiveLinkColor = ByteColors.Primary,
            Location = new Point(0, 310),
            AutoSize = true
        };
        forgotPinLink.LinkClicked += ForgotPinLink_LinkClicked;

        // Error label
        var errorLabel = new Label
        {
            Name = "lblError",
            Font = FontLoader.CreateBodyFont(10),
            ForeColor = ByteColors.Danger,
            AutoSize = true,
            Location = new Point(0, 350),
            Visible = false
        };

        rightPanel.Controls.Add(errorLabel);
        rightPanel.Controls.Add(forgotPinLink);
        rightPanel.Controls.Add(loginButton);
        rightPanel.Controls.Add(togglePasswordBtn);
        rightPanel.Controls.Add(passwordTextBox);
        rightPanel.Controls.Add(usernameTextBox);
        rightPanel.Controls.Add(welcomeLabel);

        Controls.Add(rightPanel);
        Controls.Add(leftPanel);

        ResumeLayout(false);
    }

    private void InitializeCustomStyles()
    {
        // Apply MaterialSkin theme
        MaterialTheme.ApplyToForm(this);
        
        // Add fade-in animation
        Opacity = 0;
        var fadeInTimer = new Timer { Interval = 16 };
        fadeInTimer.Tick += (s, e) =>
        {
            Opacity += 0.05;
            if (Opacity >= 1)
            {
                Opacity = 1;
                fadeInTimer.Stop();
                fadeInTimer.Dispose();
            }
        };
        fadeInTimer.Start();
    }

    private void TogglePassword_Click(object? sender, EventArgs e)
    {
        if (sender is MaterialButton btn && btn.Tag is MaterialTextBox2 textBox)
        {
            textBox.UseSystemPasswordChar = !textBox.UseSystemPasswordChar;
            btn.Icon = textBox.UseSystemPasswordChar 
                ? FontAwesome.Sharp.IconChar.Eye 
                : FontAwesome.Ships.IconChar.EyeSlash;
        }
    }

    private async void BtnLogin_Click(object? sender, EventArgs e)
    {
        var txtUsername = Controls.Find("txtUsername", true).FirstOrDefault() as MaterialTextBox2;
        var txtPassword = Controls.Find("txtPassword", true).FirstOrDefault() as MaterialTextBox2;
        var lblError = Controls.Find("lblError", true).FirstOrDefault() as Label;
        var btnLogin = Controls.Find("btnLogin", true).FirstOrDefault() as MaterialButton;

        if (txtUsername == null || txtPassword == null || lblError == null || btnLogin == null)
            return;

        var username = txtUsername.Text.Trim();
        var password = txtPassword.Text;

        if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
        {
            lblError.Text = "Please enter both username and password.";
            lblError.Visible = true;
            return;
        }

        // Disable button during login
        btnLogin.Enabled = false;
        btnLogin.Text = "Logging in...";
        lblError.Visible = false;

        try
        {
            var (success, errorMessage) = await _authService.LoginAsync(username, password);

            if (success)
            {
                // Open main shell
                var mainShell = new MainShellForm();
                mainShell.Show();
                Hide();
            }
            else
            {
                lblError.Text = errorMessage ?? "Login failed.";
                lblError.Visible = true;
                _loginAttempts++;
            }
        }
        catch (Exception ex)
        {
            lblError.Text = $"An error occurred: {ex.Message}";
            lblError.Visible = true;
        }
        finally
        {
            btnLogin.Enabled = true;
            btnLogin.Text = "LOGIN";
        }
    }

    private void ForgotPinLink_LinkClicked(object? sender, LinkLabelLinkClickedEventArgs e)
    {
        var recoveryForm = new RecoveryForm();
        recoveryForm.ShowDialog(this);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        _lockCountdownTimer?.Stop();
        _lockCountdownTimer?.Dispose();
        base.OnFormClosing(e);
    }
}
