using Avalonia.Styling;
using StillDeep.Examples.Camping.Shell;

namespace StillDeep.Examples.Camping.Nightclub;

/// <summary>The nightclub: admissions at the door, coat check and bar.</summary>
public static class Program
{
    /// <summary>Name, tabs and colours of this post; every screen comes from the Shell.</summary>
    public static PostDesign Design { get; } = new()
    {
        Title = lang => lang.L("Discothèque", "Nightclub"),
        Tabs = tabs => [tabs.Door, tabs.BarSale, tabs.Customers, tabs.Invoices, tabs.Devices],
        // A dark room: its own colours, dark until the employee chooses otherwise.
        Palette = new Uri("avares://StillDeep.Examples.Camping.Nightclub/Assets/Palette.axaml"),
        DefaultTheme = ThemeVariant.Dark,
    };

    // STA, like every Avalonia program: on Windows, the clipboard, drag and drop and the system printer
    // (StillDeep.Pos.Devices.Windows) require it from the UI thread; elsewhere the attribute changes nothing.
    [STAThread]
    public static int Main(string[] args) => CampApp.Run(args, Design);
}
