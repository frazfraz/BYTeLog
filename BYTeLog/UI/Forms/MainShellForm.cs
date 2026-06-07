using MaterialSkin.Controls;
using BYTeLog.UI.Theme;
using FontAwesome.Sharp;

namespace BYTeLog.UI.Forms;

/// <summary>
/// Main shell form - the application container after login.
/// Features a collapsible sidebar, header bar, main content area, and status bar.
/// </summary>
public partial class MainShellForm : MaterialForm
{
    private Panel _sidebarPanel = null!;
    private Panel _headerPanel = null!;
    private Panel _mainContentPanel = null!;
    private Panel _statusBarPanel = null!;
    private Timer _sidebarToggleTimer = null!;
    private bool _sidebarExpanded = true;
    private readonly int _sidebarExpandedWidth = 240;
    private readonly int _sidebarCollapsedWidth = 60;

    // Navigation buttons
    private readonly List<SidebarNavButton> _navButtons = new();
    private SidebarNavButton? _activeButton;

    public MainShellForm()
    {
        InitializeComponent();
        InitializeSidebarNavigation();
        LoadDashboardView();
        MaterialTheme.ApplyToForm(this);
    }

    private void InitializeComponent()
    {
        SuspendLayout();

        Name = "MainShellForm";
        Text = "BYTeLog";
        ClientSize = new Size(1400, 900);
        WindowState = FormWindowState.Maximized;
        FormBorderStyle = FormBorderStyle.None;

        // Sidebar panel
        _sidebarPanel = new Panel
        {
            Dock = DockStyle.Left,
            Width = _sidebarExpandedWidth,
            BackColor = ByteColors.SidebarBackground,
            Name = "SidebarPanel"
        };

        // Header panel
        _headerPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 60,
            BackColor = ByteColors.Surface,
            Name = "HeaderPanel"
        };

        // Main content panel
        _mainContentPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = ByteColors.Background,
            AutoScroll = true,
            Name = "MainContentPanel"
        };

        // Status bar panel
        _statusBarPanel = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 30,
            BackColor = ByteColors.PrimaryDark,
            Name = "StatusBarPanel"
        };

        // Logo in sidebar
        var logoLabel = new Label
        {
            Text = "BYTeLog",
            Font = FontLoader.CreateDisplayFont(18, FontStyle.Bold),
            ForeColor = Color.White,
            AutoSize = false,
            TextAlign = ContentAlignment.MiddleCenter,
            Location = new Point(0, 20),
            Width = _sidebarExpandedWidth,
            Height = 50
        };
        _sidebarPanel.Controls.Add(logoLabel);

        // Collapse/Expand toggle button
        var toggleBtn = new MaterialButton
        {
            Name = "btnToggleSidebar",
            Text = "",
            IconType = MaterialButton.MaterialIconContentType.Icon,
            Icon = IconChar.ChevronLeft,
            Size = new Size(30, 30),
            Location = new Point(_sidebarExpandedWidth - 35, 15),
            BackColor = ByteColors.SidebarBackground,
            ForegroundColor = ByteColors.SidebarText
        };
        toggleBtn.Click += ToggleSidebar_Click;
        _sidebarPanel.Controls.Add(toggleBtn);

        // Header title label
        var headerTitle = new Label
        {
            Name = "lblModuleTitle",
            Text = "Dashboard",
            Font = FontLoader.CreateDisplayFont(20, FontStyle.Bold),
            ForeColor = ByteColors.TextPrimary,
            AutoSize = true,
            Location = new Point(30, 15)
        };
        _headerPanel.Controls.Add(headerTitle);

        // User info panel in header
        var userInfoPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            FlowDirection = FlowDirection.RightToLeft,
            AutoSize = true,
            Padding = new Padding(20, 10, 20, 10)
        };

        var userLabel = new Label
        {
            Name = "lblUserInfo",
            Text = "Loading...",
            Font = FontLoader.CreateBodyFont(11),
            ForeColor = ByteColors.TextSecondary,
            AutoSize = true,
            TextAlign = ContentAlignment.MiddleRight
        };
        userInfoPanel.Controls.Add(userLabel);

        // Notification bell
        var notificationBell = new PictureBox
        {
            Name = "picNotificationBell",
            Size = new Size(30, 30),
            Margin = new Padding(10, 0, 0, 0),
            Cursor = Cursors.Hand,
            Image = GetIconImage(IconChar.Bell)
        };
        notificationBell.Click += NotificationBell_Click;
        userInfoPanel.Controls.Add(notificationBell);

        _headerPanel.Controls.Add(userInfoPanel);

        // Status bar labels
        var statusBarFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(20, 0, 20, 0)
        };

        var connectionStatusLabel = new Label
        {
            Name = "lblConnectionStatus",
            Text = "● Connected",
            Font = FontLoader.CreateBodyFont(9),
            ForeColor = ByteColors.Success,
            AutoSize = true,
            Margin = new Padding(0, 5, 20, 0)
        };
        statusBarFlow.Controls.Add(connectionStatusLabel);

        var activeTermLabel = new Label
        {
            Name = "lblActiveTerm",
            Text = "Term: Loading...",
            Font = FontLoader.CreateBodyFont(9),
            ForeColor = Color.White,
            AutoSize = true,
            Margin = new Padding(0, 5, 20, 0)
        };
        statusBarFlow.Controls.Add(activeTermLabel);

        var lastActionLabel = new Label
        {
            Name = "lblLastAction",
            Text = "Last action: --",
            Font = FontLoader.CreateBodyFont(9),
            ForeColor = Color.White,
            AutoSize = true,
            Margin = new Padding(0, 5, 0, 0)
        };
        statusBarFlow.Controls.Add(lastActionLabel);

        _statusBarPanel.Controls.Add(statusBarFlow);

        // Add panels to form
        Controls.Add(_mainContentPanel);
        Controls.Add(_statusBarPanel);
        Controls.Add(_headerPanel);
        Controls.Add(_sidebarPanel);

        ResumeLayout(false);
    }

    private void InitializeSidebarNavigation()
    {
        int yPos = 100;
        int buttonHeight = 50;

        // Define navigation items (icon, text, view type, permission required)
        var navItems = new (IconChar Icon, string Text, string ViewType, string Permission)[]
        {
            (IconChar.Home, "Dashboard", "DashboardView", ""),
            (IconChar.User, "Students", "StudentView", "students:view"),
            (IconChar.ShieldHalmed, "Officers", "OfficerView", "officers:view"),
            (IconChar.Calendar, "Activities", "ActivityView", "activities:view"),
            (IconChar.ClipboardCheck, "Attendance", "AttendanceView", "attendance:view"),
            (IconChar.IdCard, "Membership", "MembershipView", "membership:view"),
            (IconChar.ExclamationTriangle, "Penalties", "PenaltyView", "penalties:view"),
            (IconChar.MoneyBill, "Payments", "PaymentView", "payments:view"),
            (IconChar.FileSignature, "Clearance", "ClearanceView", "clearance:view"),
            (IconChar.BoxArchive, "Archive", "ArchiveView", "students:view"),
            (IconChar.Gear, "Settings", "SettingsView", "settings:manage")
        };

        foreach (var item in navItems)
        {
            var button = new SidebarNavButton(item.Icon, item.Text, item.ViewType, item.Permission)
            {
                Location = new Point(5, yPos),
                Size = new Size(_sidebarExpandedWidth - 10, buttonHeight),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            button.Click += NavButton_Click;
            _navButtons.Add(button);
            _sidebarPanel.Controls.Add(button);
            yPos += buttonHeight + 5;
        }

        // Logout button at bottom
        var logoutButton = new SidebarNavButton(IconChar.SignOutAlt, "Logout", "Logout", "")
        {
            Location = new Point(5, _sidebarPanel.Height - 60),
            Size = new Size(_sidebarExpandedWidth - 10, buttonHeight),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
            IsLogoutButton = true
        };
        logoutButton.Click += LogoutButton_Click;
        _navButtons.Add(logoutButton);
        _sidebarPanel.Controls.Add(logoutButton);
    }

    private void NavButton_Click(object? sender, EventArgs e)
    {
        if (sender is SidebarNavButton button && !button.IsLogoutButton)
        {
            SetActiveButton(button);
            LoadView(button.ViewType);
            UpdateModuleTitle(button.Text);
        }
    }

    private void LogoutButton_Click(object? sender, EventArgs e)
    {
        var result = MessageBox.Show(
            "Are you sure you want to logout?",
            "Confirm Logout",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (result == DialogResult.Yes)
        {
            Core.Security.SessionContext.Instance.Logout();
            
            // Close main shell and reopen login
            Hide();
            var loginForm = new LoginForm();
            loginForm.FormClosed += (s, args) => Close();
            loginForm.Show();
        }
    }

    private void SetActiveButton(SidebarNavButton button)
    {
        if (_activeButton != null)
        {
            _activeButton.IsActive = false;
        }
        _activeButton = button;
        button.IsActive = true;
    }

    private void LoadView(string viewType)
    {
        _mainContentPanel.Controls.Clear();

        // In production, this would use dependency injection or a factory
        // For now, we'll create views directly
        UserControl? view = viewType switch
        {
            "DashboardView" => CreateDashboardView(),
            "StudentView" => CreatePlaceholderView("Student Management"),
            "OfficerView" => CreatePlaceholderView("Officer Management"),
            "ActivityView" => CreatePlaceholderView("Activity Management"),
            "AttendanceView" => CreatePlaceholderView("Attendance Tracking"),
            "MembershipView" => CreatePlaceholderView("Membership Management"),
            "PenaltyView" => CreatePlaceholderView("Penalty Management"),
            "PaymentView" => CreatePlaceholderView("Payment Processing"),
            "ClearanceView" => CreatePlaceholderView("Clearance Generation"),
            "ArchiveView" => CreatePlaceholderView("Archive Management"),
            "SettingsView" => CreatePlaceholderView("System Settings"),
            _ => CreatePlaceholderView(viewType)
        };

        if (view != null)
        {
            view.Dock = DockStyle.Fill;
            _mainContentPanel.Controls.Add(view);
        }
    }

    private void LoadDashboardView()
    {
        var dashboard = CreateDashboardView();
        dashboard.Dock = DockStyle.Fill;
        _mainContentPanel.Controls.Add(dashboard);
        UpdateUserInfo();
    }

    private UserControl CreateDashboardView()
    {
        return new DashboardView();
    }

    private UserControl CreatePlaceholderView(string title)
    {
        var panel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(30) };
        
        var titleLabel = new Label
        {
            Text = $"{title} Module",
            Font = FontLoader.CreateDisplayFont(24, FontStyle.Bold),
            ForeColor = ByteColors.TextPrimary,
            AutoSize = true,
            Location = new Point(0, 20)
        };
        
        var descLabel = new Label
        {
            Text = "This module is under development.",
            Font = FontLoader.CreateBodyFont(12),
            ForeColor = ByteColors.TextSecondary,
            AutoSize = true,
            Location = new Point(0, 70)
        };

        panel.Controls.Add(descLabel);
        panel.Controls.Add(titleLabel);
        
        return panel;
    }

    private void UpdateModuleTitle(string title)
    {
        var lblTitle = _headerPanel.Controls.Find("lblModuleTitle", true).FirstOrDefault() as Label;
        if (lblTitle != null)
        {
            lblTitle.Text = title;
        }
    }

    private void UpdateUserInfo()
    {
        var session = Core.Security.SessionContext.Instance;
        var lblInfo = _headerPanel.Controls.Find("lblUserInfo", true).FirstOrDefault() as Label;
        var lblTerm = _statusBarPanel.Controls.Find("lblActiveTerm", true).FirstOrDefault() as Label;

        if (lblInfo != null && session.CurrentUser != null)
        {
            lblInfo.Text = $"{session.CurrentStudent?.FullName ?? "Unknown"}\n{session.CurrentRole?.Title ?? "Member"}";
        }

        if (lblTerm != null && session.ActiveTerm != null)
        {
            lblTerm.Text = $"Term: {session.ActiveTerm.DisplayName}";
        }
        else if (lblTerm != null)
        {
            lblTerm.Text = "Term: Not set";
        }
    }

    private void ToggleSidebar_Click(object? sender, EventArgs e)
    {
        _sidebarToggleTimer ??= new Timer { Interval = 10 };
        _sidebarToggleTimer.Tick -= SidebarToggleTimer_Tick;
        _sidebarToggleTimer.Tick += SidebarToggleTimer_Tick;
        _sidebarToggleTimer.Start();
    }

    private void SidebarToggleTimer_Tick(object? sender, EventArgs e)
    {
        if (_sidebarExpanded)
        {
            _sidebarPanel.Width -= 10;
            if (_sidebarPanel.Width <= _sidebarCollapsedWidth)
            {
                _sidebarPanel.Width = _sidebarCollapsedWidth;
                _sidebarToggleTimer.Stop();
                _sidebarExpanded = false;
                
                // Update toggle button icon
                var toggleBtn = _sidebarPanel.Controls.Find("btnToggleSidebar", true).FirstOrDefault() as MaterialButton;
                if (toggleBtn != null)
                {
                    toggleBtn.Icon = IconChar.ChevronRight;
                    toggleBtn.Location = new Point(_sidebarCollapsedWidth - 35, 15);
                }

                // Hide nav button text
                foreach (var btn in _navButtons)
                {
                    btn.ShowText = false;
                }
            }
        }
        else
        {
            _sidebarPanel.Width += 10;
            if (_sidebarPanel.Width >= _sidebarExpandedWidth)
            {
                _sidebarPanel.Width = _sidebarExpandedWidth;
                _sidebarToggleTimer.Stop();
                _sidebarExpanded = true;
                
                // Update toggle button icon
                var toggleBtn = _sidebarPanel.Controls.Find("btnToggleSidebar", true).FirstOrDefault() as MaterialButton;
                if (toggleBtn != null)
                {
                    toggleBtn.Icon = IconChar.ChevronLeft;
                    toggleBtn.Location = new Point(_sidebarExpandedWidth - 35, 15);
                }

                // Show nav button text
                foreach (var btn in _navButtons)
                {
                    btn.ShowText = true;
                }
            }
        }
    }

    private void NotificationBell_Click(object? sender, EventArgs e)
    {
        MessageBox.Show("Notifications feature coming soon!", "Notifications", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private Image GetIconImage(IconChar icon)
    {
        // Helper to get icon as image
        using var iconBitmap = new Bitmap(30, 30);
        using var g = Graphics.FromImage(iconBitmap);
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        
        var iconBrush = new SolidBrush(ByteColors.SidebarText);
        var iconRect = new Rectangle(0, 0, 30, 30);
        
        // Draw placeholder (in production, use actual FontAwesome rendering)
        g.FillEllipse(iconBrush, iconRect);
        
        return new Bitmap(iconBitmap);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        _sidebarToggleTimer?.Stop();
        _sidebarToggleTimer?.Dispose();
        base.OnFormClosing(e);
    }
}

/// <summary>
/// Custom sidebar navigation button control.
/// </summary>
public class SidebarNavButton : Panel
{
    private readonly IconChar _icon;
    private readonly string _text;
    private bool _isActive;
    private bool _showText = true;
    private bool _isHovered;

    public string ViewType { get; }
    public string RequiredPermission { get; }
    public bool IsLogoutButton { get; set; }

    public bool IsActive
    {
        get => _isActive;
        set
        {
            _isActive = value;
            Invalidate();
        }
    }

    public bool ShowText
    {
        get => _showText;
        set
        {
            _showText = value;
            Invalidate();
        }
    }

    public SidebarNavButton(IconChar icon, string text, string viewType, string requiredPermission)
    {
        _icon = icon;
        _text = text;
        ViewType = viewType;
        RequiredPermission = requiredPermission;
        
        Cursor = Cursors.Hand;
        DoubleBuffered = true;
        
        MouseEnter += (s, e) => { _isHovered = true; Invalidate(); };
        MouseLeave += (s, e) => { _isHovered = false; Invalidate(); };
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);

        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

        // Background
        var bgColor = _isActive ? Color.FromArgb(30, 255, 255, 255) 
                     : _isHovered ? Color.FromArgb(15, 255, 255, 255) 
                     : Color.Transparent;
        
        using var bgBrush = new SolidBrush(bgColor);
        g.FillRectangle(bgBrush, ClientRectangle);

        // Active left border
        if (_isActive)
        {
            using var accentBrush = new SolidBrush(ByteColors.SidebarActive);
            g.FillRectangle(accentBrush, new Rectangle(0, 0, 4, Height));
        }

        // Icon
        var iconSize = 20;
        var iconX = _showText ? 20 : (Width - iconSize) / 2;
        var iconY = (Height - iconSize) / 2;
        
        using var iconBrush = new SolidBrush(_isActive ? ByteColors.SidebarActive : ByteColors.SidebarText);
        
        // Draw icon placeholder (in production, render actual FontAwesome icon)
        var iconRect = new Rectangle(iconX, iconY, iconSize, iconSize);
        g.FillEllipse(iconBrush, iconRect);

        // Text
        if (_showText)
        {
            var textColor = _isActive ? Color.White : ByteColors.SidebarText;
            using var textBrush = new SolidBrush(textColor);
            
            var textFormat = new StringFormat
            {
                LineAlignment = StringAlignment.Center,
                Trimming = StringTrimming.EllipsisCharacter
            };
            
            var textRect = new Rectangle(50, 0, Width - 55, Height);
            g.DrawString(_text, FontLoader.CreateBodyFont(11), textBrush, textRect, textFormat);
        }
    }
}
