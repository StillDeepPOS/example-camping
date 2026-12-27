using StillDeep.Examples.Camping.Shell;

namespace StillDeep.Examples.Camping.Store;

/// <summary>The camp store: groceries, firewood and bulk candy, paid or put on the account of a site, delivered or not.</summary>
public static class Program
{
    /// <summary>Name, tabs and colours of this post; every screen comes from the Shell.</summary>
    public static PostDesign Design { get; } = new()
    {
        Title = lang => lang.L("Dépanneur", "Camp store"),
        Tabs = tabs => [tabs.Store, tabs.Deliveries, tabs.Customers, tabs.Map, tabs.Invoices, tabs.Devices],
    };

    // STA, like every Avalonia program: on Windows, the clipboard, drag and drop and the system printer
    // (StillDeep.Pos.Devices.Windows) require it from the UI thread; elsewhere the attribute changes nothing.
    [STAThread]
    public static int Main(string[] args) => CampApp.Run(args, Design);
}
