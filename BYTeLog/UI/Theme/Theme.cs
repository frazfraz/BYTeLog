using System.Drawing.Text;
using MaterialSkin;

namespace BYTeLog.UI.Theme;

/// <summary>
/// Custom font loader for embedding Google Fonts.
/// </summary>
public static class FontLoader
{
    private static readonly PrivateFontCollection FontCollection = new();

    public static FontFamily? Montserrat { get; private set; }
    public static FontFamily? Nunito { get; private set; }
    public static FontFamily? JetBrainsMono { get; private set; }

    /// <summary>
    /// Initializes embedded fonts from resources.
    /// </summary>
    public static void Initialize()
    {
        try
        {
            // In production, these would be embedded resources
            // For now, we'll use system fallback fonts
            Montserrat = FontFamily.Families.FirstOrDefault(f => f.Name == "Montserrat") 
                         ?? FontFamily.GenericSansSerif;
            
            Nunito = FontFamily.Families.FirstOrDefault(f => f.Name == "Nunito") 
                     ?? FontFamily.GenericSansSerif;
            
            JetBrainsMono = FontFamily.Families.FirstOrDefault(f => f.Name == "JetBrains Mono") 
                            ?? FontFamily.GenericMonospace;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Font loading warning: {ex.Message}");
            Montserrat = FontFamily.GenericSansSerif;
            Nunito = FontFamily.GenericSansSerif;
            JetBrainsMono = FontFamily.GenericMonospace;
        }
    }

    public static Font CreateDisplayFont(float size, FontStyle style = FontStyle.Bold)
    {
        return new Font(Montserrat, size, style);
    }

    public static Font CreateBodyFont(float size, FontStyle style = FontStyle.Regular)
    {
        return new Font(Nunito, size, style);
    }

    public static Font CreateMonospaceFont(float size, FontStyle style = FontStyle.Regular)
    {
        return new Font(JetBrainsMono, size, style);
    }
}

/// <summary>
/// Color constants matching the BYTe brand palette.
/// </summary>
public static class ByteColors
{
    // Primary colors
    public static readonly Color Primary = ColorTranslator.FromHtml("#0D47A1");
    public static readonly Color PrimaryDark = ColorTranslator.FromHtml("#002171");
    public static readonly Color Accent = ColorTranslator.FromHtml("#00B0FF");

    // Backgrounds
    public static readonly Color Background = ColorTranslator.FromHtml("#F5F7FA");
    public static readonly Color Surface = ColorTranslator.FromHtml("#FFFFFF");
    public static readonly Color SidebarBackground = ColorTranslator.FromHtml("#1A1D2E");
    public static readonly Color SidebarText = ColorTranslator.FromHtml("#A0AEC0");
    public static readonly Color SidebarActive = ColorTranslator.FromHtml("#00B0FF");

    // Status colors
    public static readonly Color Success = ColorTranslator.FromHtml("#4CAF50");
    public static readonly Color SuccessDark = ColorTranslator.FromHtml("#2E7D32");
    public static readonly Color Warning = ColorTranslator.FromHtml("#FFC107");
    public static readonly Color WarningDark = ColorTranslator.FromHtml("#F57F17");
    public static readonly Color Danger = ColorTranslator.FromHtml("#EF5350");
    public static readonly Color DangerDark = ColorTranslator.FromHtml("#C62828");

    // Text colors
    public static readonly Color TextPrimary = ColorTranslator.FromHtml("#1A202C");
    public static readonly Color TextSecondary = ColorTranslator.FromHtml("#718096");
}

/// <summary>
/// MaterialSkin theme initializer.
/// </summary>
public static class MaterialTheme
{
    private static MaterialSkinManager? _materialSkinManager;

    public static MaterialSkinManager Instance
    {
        get
        {
            if (_materialSkinManager == null)
            {
                _materialSkinManager = MaterialSkinManager.Instance;
                Initialize();
            }
            return _materialSkinManager;
        }
    }

    public static void Initialize()
    {
        if (_materialSkinManager == null)
        {
            _materialSkinManager = MaterialSkinManager.Instance;
        }

        // Set theme to light with custom primary color
        _materialSkinManager.Theme = MaterialSkinManager.Themes.LIGHT;
        
        // Set BYTe primary color
        _materialSkinManager.ColorScheme = new ColorScheme(
            Primary.Blue800,      // Primary
            Primary.Blue900,      // Darker
            Primary.Blue500,      // Lighter
            Accent.LightBlue400,  // Accent
            TextShade.WHITE       // Text shade
        );

        // Apply consistent font settings
        _materialSkinManager.FontType = new Font(FontLoader.Nunito ?? FontFamily.GenericSansSerif, 10);
    }

    public static void ApplyToForm(Form form)
    {
        if (form is MaterialSkin.Controls.MaterialForm materialForm)
        {
            materialForm.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        }
    }
}
