using SimpleCamping.Core;
using SimpleCamping.Forms;

namespace SimpleCamping.FrontDesk;

internal static class Program
{
    /// <summary>
    /// The front desk: arrivals, departures and new stays. Settings (label, printer, demo post) are in pos.json next to the executable.
    /// <c>--lang en</c> shows the screens in English.
    /// </summary>
    [STAThread]
    public static void Main(string[] args)
    {
        Lang.Use(args);
        ApplicationConfiguration.Initialize();
        Application.Run(new PostWindow(Lang.T("Accueil", "Front desk"), post => new WorkView(post,
            WorkTab.Of(Lang.T("Séjours", "Stays"), () => new StaysView(post)),
            WorkTab.Of(Lang.T("Nouveau séjour", "New stay"), () => new BookingView(post)))));
    }
}
