using LocalExile.Client.Sdk.Engine;

namespace DualMod.AllTheCommands.Client.Ui;

/// <summary>
/// Places a control by its top-left corner. <see cref="IUiControl.SetPosition"/> offsets a control from where it would
/// sit centred in its parent (see MainWindow), for controls loaded from a .ui as for those made in code.
/// </summary>
public static class UiPlace
{
    /// <summary>The SetPosition value that puts a control's near edge at <paramref name="edge"/> in its parent.</summary>
    public static float Offset(float edge, float size, float parentSize) => edge - (parentSize - size) / 2f;

    /// <summary>Sizes a control and puts its top-left corner at (left, top) in a parent of the given size.</summary>
    public static void At(IUiControl control, float left, float top, float width, float height, float parentWidth, float parentHeight)
    {
        control.SetSize(width, height);
        control.SetPosition(Offset(left, width, parentWidth), Offset(top, height, parentHeight));
    }
}
