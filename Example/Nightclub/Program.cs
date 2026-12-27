using SimpleCamping.Core;
using SimpleCamping.Forms;

namespace SimpleCamping.Nightclub;

internal static class Program
{
    /// <summary>
    /// The nightclub: admissions, coat check and bar. Settings (label, printer, demo post) are in pos.json next to the executable.
    /// <c>--lang en</c> shows the screens in English.
    /// </summary>
    [STAThread]
    public static void Main(string[] args)
    {
        Lang.Use(args);
        ApplicationConfiguration.Initialize();
        Application.Run(new PostWindow(Lang.T("Discothèque", "Nightclub"), post => new WorkView(post,
            WorkTab.Of(Lang.T("Porte", "Door"), () => new DoorView(post)),
            WorkTab.Of(Lang.T("Bar", "Bar"), () => new CatalogView(post, Catalog.Bar)))));
    }
}
