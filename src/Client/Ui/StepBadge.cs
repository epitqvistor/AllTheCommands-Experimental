using LocalExile.Client.Sdk.Engine;

namespace DualMod.AllTheCommands.Client.Ui;

/// <summary>
/// A panel's step number (tools/gen_ui.py's <c>title(id, ..., number=n)</c>): <c>{id}_badge</c> while the step is to do,
/// its green twin <c>{id}_badge_done</c> once it is done.
/// </summary>
public sealed class StepBadge
{
    /// <summary>What a numbered title's badge and ornament take from its text's width (gen_ui.py: TITLE_ROOM).</summary>
    public const float TitleRoom = 80f;

    private readonly IUiControl? _todo, _done;

    public StepBadge(IUiControl layout, string id)
    {
        _todo = layout.Find<IUiControl>($"{id}_badge");
        _done = layout.Find<IUiControl>($"{id}_badge_done");
    }

    public void Set(bool done)
    {
        if (_todo is not null) _todo.Visible = !done;
        if (_done is not null) _done.Visible = done;
    }
}
