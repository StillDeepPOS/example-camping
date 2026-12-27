using StillDeep.Examples.Camping.Shell;
using StillDeep.Examples.Camping.Shell.Dialogs;
using StillDeep.Examples.Camping.Shell.Views;
using StillDeep.Examples.Camping.Shell.Chat;
using StillDeep.Examples.Camping.Shell.Ui;

namespace StillDeep.Examples.Camping.Tests;

public sealed class SearchTurnsTests
{
    [Fact]
    public void A_search_already_sent_when_a_scan_shows_its_choices_no_longer_fills_the_showcase()
    {
        SearchTurns searches = new();
        int typed = searches.Begin();   // search of the input sent before Enter

        searches.Invalidate();           // Enter: the scan shows its own choices

        Assert.False(searches.IsCurrent(typed));
    }

    [Fact]
    public void Only_the_latest_search_fills_the_showcase()
    {
        SearchTurns searches = new();
        int first = searches.Begin();
        int second = searches.Begin();

        Assert.False(searches.IsCurrent(first));
        Assert.True(searches.IsCurrent(second));
    }
}
