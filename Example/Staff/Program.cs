using SimpleCamping.Core;
using SimpleCamping.Forms;

namespace SimpleCamping.Staff;

internal static class Program
{
    /// <summary>
    /// The staff app: deliveries, occupied sites and sales at the site. Settings (label, printer, demo post) are in pos.json next to the executable.
    /// <c>--lang en</c> shows the screens in English.
    /// </summary>
    [STAThread]
    public static void Main(string[] args)
    {
        Lang.Use(args);
        ApplicationConfiguration.Initialize();
        Application.Run(new PostWindow(Lang.T("Employés", "Staff"), post => new WorkView(post,
            WorkTab.Of(Lang.T("Livraisons", "Deliveries"), () => new DeliveriesView(post)),
            WorkTab.Of(Lang.T("Terrains occupés", "Occupied sites"), () => new OccupiedView(post)),
            WorkTab.Of(Lang.T("Articles", "Items"), () => new CatalogView(post, Catalog.Store)))));
    }
}
