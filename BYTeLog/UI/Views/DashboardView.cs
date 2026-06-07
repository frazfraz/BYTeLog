using System.Drawing;
using MaterialSkin.Controls;
using BYTeLog.UI.Theme;
using FontAwesome.Sharp;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.WinForms;

namespace BYTeLog.UI.Views;

/// <summary>
/// Dashboard view - shown immediately after login.
/// Displays KPI cards, charts, and recent activity feed.
/// </summary>
public partial class DashboardView : UserControl
{
    private readonly DashboardService _dashboardService;

    public DashboardView()
    {
        _dashboardService = new Core.Services.DashboardService(Core.Database.DbContext.Instance);
        InitializeComponent();
        LoadDashboardDataAsync();
    }

    private void InitializeComponent()
    {
        SuspendLayout();

        Name = "DashboardView";
        Dock = DockStyle.Fill;
        AutoScroll = true;
        Padding = new Padding(30);
        BackColor = ByteColors.Background;

        // Main layout - vertical FlowLayoutPanel
        var mainLayout = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            Padding = new Padding(0)
        };

        // Top row - KPI Cards
        var kpiPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 140,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true,
            Padding = new Padding(0, 0, 0, 20),
            MinimumSize = new Size(0, 140)
        };

        // Create KPI cards
        var kpiTotalMembers = CreateKpiCard("Total Active Members", "Loading...", IconChar.Users, ByteColors.Primary);
        var kpiComplianceRate = CreateKpiCard("Membership Compliance", "Loading...", IconChar.ChartPie, ByteColors.Success);
        var kpiPendingPenalties = CreateKpiCard("Pending Penalties", "Loading...", IconChar.ExclamationTriangle, ByteColors.Warning);
        var kpiUpcomingActivities = CreateKpiCard("Upcoming Activities", "Loading...", IconChar.Calendar, ByteColors.Accent);

        kpiPanel.Controls.Add(kpiTotalMembers);
        kpiPanel.Controls.Add(kpiComplianceRate);
        kpiPanel.Controls.Add(kpiPendingPenalties);
        kpiPanel.Controls.Add(kpiUpcomingActivities);

        // Middle row - Charts
        var chartsPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 350,
            ColumnCount = 2,
            RowCount = 1,
            Padding = new Padding(0, 0, 0, 20),
            MinimumSize = new Size(0, 350)
        };
        chartsPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        chartsPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));

        // Membership Distribution Chart (Donut)
        var membershipChartCard = CreateChartCard("Membership Distribution");
        var membershipChart = new CartesianChart
        {
            Dock = DockStyle.Fill,
            Name = "chartMembership"
        };
        membershipChartCard.Controls.Add(membershipChart);

        // Penalty Status Chart (Bar)
        var penaltyChartCard = CreateChartCard("Penalty Status Breakdown");
        var penaltyChart = new CartesianChart
        {
            Dock = DockStyle.Fill,
            Name = "chartPenalty"
        };
        penaltyChartCard.Controls.Add(penaltyChart);

        chartsPanel.Controls.Add(membershipChartCard, 0, 0);
        chartsPanel.Controls.Add(penaltyChartCard, 1, 0);

        // Bottom row - Recent Payments
        var recentPaymentsPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 300,
            MinimumSize = new Size(0, 300),
            Padding = new Padding(0, 0, 0, 20)
        };

        var recentPaymentsTitle = new Label
        {
            Text = "Recent Payments",
            Font = FontLoader.CreateDisplayFont(16, FontStyle.Bold),
            ForeColor = ByteColors.TextPrimary,
            AutoSize = true,
            Location = new Point(0, 15)
        };

        var paymentsGrid = new DataGridView
        {
            Name = "gridRecentPayments",
            Location = new Point(0, 55),
            Size = new Size(recentPaymentsPanel.Width - 30, 230),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
            BackgroundColor = ByteColors.Surface,
            BorderStyle = BorderStyle.None,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            ReadOnly = true,
            RowTemplate.Height = 40,
            ColumnHeadersVisible = true
        };

        // Style the grid
        paymentsGrid.ColumnHeadersDefaultCellStyle.Font = FontLoader.CreateBodyFont(10, FontStyle.Bold);
        paymentsGrid.ColumnHeadersDefaultCellStyle.ForeColor = ByteColors.TextSecondary;
        paymentsGrid.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;
        paymentsGrid.ColumnHeadersHeight = 35;
        paymentsGrid.EnableHeadersVisualStyles = false;
        paymentsGrid.ColumnHeadersBorderWidth = 0;
        paymentsGrid.RowTemplate.DefaultCellStyle.Font = FontLoader.CreateBodyFont(10);
        paymentsGrid.RowTemplate.DefaultCellStyle.ForeColor = ByteColors.TextPrimary;
        paymentsGrid.RowTemplate.DefaultCellStyle.Padding = new Padding(5, 0, 5, 0);
        paymentsGrid.RowHeadersVisible = false;
        paymentsGrid.GridColor = Color.FromArgb(240, 240, 240);
        paymentsGrid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(250, 250, 252);

        // Add columns
        paymentsGrid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "colStudent",
            HeaderText = "Student",
            Width = 200
        });
        paymentsGrid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "colAmount",
            HeaderText = "Amount",
            Width = 100
        });
        paymentsGrid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "colMethod",
            HeaderText = "Method",
            Width = 80
        });
        paymentsGrid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "colDate",
            HeaderText = "Date Paid",
            Width = 120
        });

        recentPaymentsPanel.Controls.Add(recentPaymentsTitle);
        recentPaymentsPanel.Controls.Add(paymentsGrid);

        // Add all to main layout
        mainLayout.Controls.Add(kpiPanel);
        mainLayout.Controls.Add(chartsPanel);
        mainLayout.Controls.Add(recentPaymentsPanel);

        Controls.Add(mainLayout);

        ResumeLayout(false);
    }

    private async void LoadDashboardDataAsync()
    {
        try
        {
            // Load KPIs
            var activeMembers = await _dashboardService.GetActiveMemberCountAsync();
            var complianceRate = await _dashboardService.GetMembershipComplianceRateAsync(
                Core.Security.SessionContext.Instance.ActiveTerm?.Term_ID ?? 0);
            var pendingPenalties = await _dashboardService.GetPendingPenaltiesCountAsync();
            var upcomingActivities = await _dashboardService.GetUpcomingActivitiesCountAsync();

            // Update KPI cards (invoke on UI thread)
            Invoke(() =>
            {
                UpdateKpiValue("kpiTotalMembers", activeMembers.ToString());
                UpdateKpiValue("kpiComplianceRate", $"{complianceRate:F1}%");
                UpdateKpiValue("kpiPendingPenalties", pendingPenalties.ToString());
                UpdateKpiValue("kpiUpcomingActivities", upcomingActivities.ToString());
            });

            // Load charts
            var membershipDist = await _dashboardService.GetMembershipDistributionAsync(
                Core.Security.SessionContext.Instance.ActiveTerm?.Term_ID ?? 0);
            var penaltyStatus = await _dashboardService.GetPenaltyStatusBreakdownAsync();

            Invoke(() =>
            {
                UpdateMembershipChart(membershipDist);
                UpdatePenaltyChart(penaltyStatus);
            });

            // Load recent payments
            var recentPayments = await _dashboardService.GetRecentPaymentsAsync(10);

            Invoke(() =>
            {
                UpdateRecentPaymentsGrid(recentPayments);
            });
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error loading dashboard: {ex.Message}");
        }
    }

    private Panel CreateKpiCard(string title, string value, IconChar icon, Color accentColor)
    {
        var card = new Panel
        {
            Name = $"kpi{title.Replace(" ", "")}",
            Size = new Size(280, 120),
            Margin = new Padding(15, 10, 15, 10),
            BackColor = ByteColors.Surface,
            MinimumSize = new Size(280, 120)
        };

        // Left accent border
        var accentPanel = new Panel
        {
            Dock = DockStyle.Left,
            Width = 6,
            BackColor = accentColor
        };

        // Content panel
        var contentPanel = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(15, 10, 15, 10)
        };

        // Icon
        var iconLabel = new Label
        {
            Text = icon.ToString(), // Placeholder for actual icon
            Font = new Font("Arial", 24),
            ForeColor = accentColor,
            Location = new Point(10, 10),
            Size = new Size(40, 40),
            TextAlign = ContentAlignment.MiddleCenter
        };

        // Title
        var titleLabel = new Label
        {
            Text = title,
            Font = FontLoader.CreateBodyFont(10),
            ForeColor = ByteColors.TextSecondary,
            Location = new Point(60, 10),
            Size = new Size(180, 25),
            AutoEllipsis = true
        };

        // Value
        var valueLabel = new Label
        {
            Name = "lblValue",
            Text = value,
            Font = FontLoader.CreateDisplayFont(28, FontStyle.Bold),
            ForeColor = ByteColors.TextPrimary,
            Location = new Point(60, 40),
            AutoSize = true
        };

        contentPanel.Controls.Add(valueLabel);
        contentPanel.Controls.Add(titleLabel);
        contentPanel.Controls.Add(iconLabel);
        card.Controls.Add(contentPanel);
        card.Controls.Add(accentPanel);

        return card;
    }

    private Panel CreateChartCard(string title)
    {
        var card = new Panel
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(15, 0, 15, 0),
            BackColor = ByteColors.Surface,
            Padding = new Padding(20)
        };

        var titleLabel = new Label
        {
            Text = title,
            Font = FontLoader.CreateDisplayFont(14, FontStyle.Bold),
            ForeColor = ByteColors.TextPrimary,
            AutoSize = true,
            Location = new Point(20, 15)
        };

        card.Controls.Add(titleLabel);

        return card;
    }

    private void UpdateKpiValue(string kpiName, string value)
    {
        var kpiCard = Controls.Find(kpiName, true).FirstOrDefault();
        if (kpiCard != null)
        {
            var lblValue = kpiCard.Controls.Find("lblValue", true).FirstOrDefault() as Label;
            if (lblValue != null)
            {
                lblValue.Text = value;
            }
        }
    }

    private void UpdateMembershipChart(IEnumerable<(string Status, int Count)> data)
    {
        var chart = Controls.Find("chartMembership", true).FirstOrDefault() as CartesianChart;
        if (chart == null) return;

        // Convert data to LiveCharts series
        var series = new List<ISeries>();
        var labels = new List<string>();
        var colors = new[] { ByteColors.Primary, ByteColors.Success, ByteColors.Danger, ByteColors.Warning };

        int i = 0;
        foreach (var item in data)
        {
            labels.Add(item.Status);
            // In production, use proper pie chart series
        }

        // Note: Full LiveCharts implementation would go here
    }

    private void UpdatePenaltyChart(IEnumerable<(string Status, int Count)> data)
    {
        var chart = Controls.Find("chartPenalty", true).FirstOrDefault() as CartesianChart;
        if (chart == null) return;

        // Note: Full LiveCharts implementation would go here
    }

    private void UpdateRecentPaymentsGrid(IEnumerable<Core.Models.Payment> payments)
    {
        var grid = Controls.Find("gridRecentPayments", true).FirstOrDefault() as DataGridView;
        if (grid == null) return;

        grid.Rows.Clear();

        foreach (var payment in payments)
        {
            grid.Rows.Add(
                $"{payment.Student?.FirstName ?? ""} {payment.Student?.LastName ?? ""}",
                $"₱{payment.Amount:F2}",
                payment.Method,
                payment.DatePaid.ToString("MMM dd, yyyy")
            );
        }
    }
}
