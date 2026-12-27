using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Interactivity;
using StillDeep.Examples.Camping.Screen;
using StillDeep.Examples.Camping.Shell;
using StillDeep.Examples.Camping.Shell.Dialogs;
using StillDeep.Examples.Camping.Shell.Ui;

namespace StillDeep.Examples.Camping.Tests;

/// <summary>Bulk with or without a named unit: the dialog hands the typed decimals to the engine, which decides.</summary>
[Collection("Avalonia")]
public sealed class QuantityDialogTests
{
    [Theory]
    [InlineData("kg")]
    [InlineData("")]
    [InlineData(null)]
    public async Task A_decimal_quantity_goes_to_the_engineAsync(string? saleUnit)
    {
        using HeadlessUnitTestSession session = HeadlessUnitTestSession.StartNew(typeof(CampScreensTests.Headless));
        decimal? typed = await session.Dispatch(async () =>
        {
            await using PostScreen screen = await PostScreen.OpenAsync(PostScreenTests.Post(), new PostScreenOptions { PostLabel = "Test" });
            await using SaleCart cart = SaleCart.Open(screen, autoFinalize: true);
            Window owner = new();
            owner.Show();
            QuantityDialog dialog = new(new PosContext(Lang.French, screen, cart) { Design = FrontDesk.Program.Design }, "Tissu", 1m, saleUnit);
            Task<decimal?> result = dialog.ShowDialog<decimal?>(owner);
            dialog.FindControl<TextBox>("Quantity")!.Text = "0,482";
            dialog.FindControl<DialogFooter>("Footer")!.FindControl<Button>("ConfirmButton")!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await PostScreenTests.Eventually(() => result.IsCompleted);
            owner.Close();
            return await result;
        }, CancellationToken.None);

        Assert.Equal(0.482m, typed);
    }
}
