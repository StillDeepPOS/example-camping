using StillDeep.Examples.Camping.Shell;

namespace StillDeep.Examples.Camping.FrontDesk;

/// <summary>The front desk: map of the sites, arrivals and departures, hall and courts, sale, customers and their accounts.</summary>
public static class Program
{
    /// <summary>Name, tabs and colours of this post; every screen comes from the Shell.</summary>
    public static PostDesign Design { get; } = new()
    {
        Title = lang => lang.L("Accueil", "Front desk"),
        Tabs = tabs => [tabs.Map, tabs.Stays, tabs.Courts, tabs.Store, tabs.Customers, tabs.Invoices, tabs.Devices],
    };

    // STA, like every Avalonia program: on Windows, the clipboard, drag and drop and the system printer
    // (StillDeep.Pos.Devices.Windows) require it from the UI thread; elsewhere the attribute changes nothing.
    [STAThread]
    public static int Main(string[] args) => CampApp.Run(args, Design);
}
