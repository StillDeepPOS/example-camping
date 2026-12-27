using StillDeep.Examples.Camping.Shell;

namespace StillDeep.Examples.Camping.Staff;

/// <summary>The staff app, held in the hand: map of the sites, deliveries, sale at the site, customers.</summary>
public static class Program
{
    /// <summary>Name, tabs and colours of this post; every screen comes from the Shell.</summary>
    public static PostDesign Design { get; } = new()
    {
        Title = lang => lang.L("Employés", "Staff"),
        Tabs = tabs => [tabs.Map, tabs.Deliveries, tabs.Store, tabs.Customers],
        Handheld = true,
    };

    // STA, like every Avalonia program: on Windows, the clipboard, drag and drop and the system printer
    // (StillDeep.Pos.Devices.Windows) require it from the UI thread; elsewhere the attribute changes nothing.
    [STAThread]
    public static int Main(string[] args) => CampApp.Run(args, Design);
}
