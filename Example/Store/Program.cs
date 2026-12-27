using SimpleCamping.Core;
using SimpleCamping.Forms;

namespace SimpleCamping.Store;

internal static class Program
{
    /// <summary>
    /// The camp store: items sold, charged to a guest or a site. Settings (label, printer, demo post) are in pos.json next to the executable.
    /// <c>--lang en</c> shows the screens in English.
    /// </summary>
    [STAThread]
    public static void Main(string[] args)
    {
        Lang.Use(args);
        ApplicationConfiguration.Initialize();
        Application.Run(new PostWindow(Lang.T("Dépanneur", "Camp store"), post => new WorkView(post,
            WorkTab.Of(Lang.T("Articles", "Items"), () => new CatalogView(post, Catalog.Store)))));
    }
}
