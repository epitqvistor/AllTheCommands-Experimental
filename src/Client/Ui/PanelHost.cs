using LocalExile.Client.Sdk.Engine;

namespace DualMod.AllTheCommands.Client.Ui;

/// <summary>
/// Picks where the window is mounted and keeps that mount safe.
/// The window used to be loaded as a top-level window (<c>Ui.Load</c>) on every open and only hidden on close. LECE 1.4.1
/// mounts top-level windows on a "captured root" that can be a transient control (a tooltip under construction) and
/// forgets its reuse cache whenever that root changes, so a later open loaded Panel.ui a second time into a parent that
/// still held the hidden copy. The game's Control::Load answers a duplicate top-level id by deleting every child of the
/// parent, which wiped the whole HUD and the escape menu. So the window is now an embedded child of the game's real UI
/// root (the top of InGameUI's parent chain), destroyed on close, and never loaded while a copy with its id exists.
/// </summary>
public static class PanelHost
{
    private const int MaxDepth = 64;

    /// <summary>The topmost ancestor of <paramref name="hud"/> (InGameUI), or <c>null</c> when there is no HUD.</summary>
    public static IUiControl? FindRoot(IUiControl? hud)
    {
        IUiControl? current = hud;
        for (int depth = 0; current is not null && depth < MaxDepth; depth++)
        {
            IUiControl? parent = current.Parent;
            if (parent is null || parent.NativeHandle == current.NativeHandle)
                return current;
            current = parent;
        }
        return null; // chain longer than any real UI tree: treat as unknown rather than guess
    }

    /// <summary>Destroys direct children of <paramref name="host"/> whose id is <paramref name="id"/>; returns how many.</summary>
    public static int RemoveLeftovers(IUiControl host, string id)
    {
        int removed = 0;
        foreach (IUiControl child in host.Children.ToArray())
        {
            if (!string.Equals(child.Id, id, StringComparison.Ordinal)) continue;
            child.Destroy();
            removed++;
        }
        return removed;
    }

    /// <summary>
    /// Whether the window <paramref name="windowHandle"/> is still a child of the root it was mounted in
    /// (<paramref name="hostHandle"/>). <paramref name="currentRoot"/> must be freshly found from the live HUD: LECE lists a
    /// wrapper's own managed children first, so the wrapper the window was created through always "contains" it, even after
    /// the game freed it. A fresh wrapper lists only the game's children.
    /// </summary>
    public enum Mount
    {
        /// <summary>The live HUD's root is the one the window was mounted in.</summary>
        Live,
        /// <summary>No HUD right now (loading an area): the root and the window may still be there; don't touch them.</summary>
        Unknown,
        /// <summary>The HUD hangs under another root: the game freed the old one with the window in it.</summary>
        Gone,
    }

    /// <summary>Where the window <paramref name="windowHandle"/> mounted in <paramref name="hostHandle"/> stands, from a root
    /// freshly found from the live HUD. A rebuilt root can reuse the old one's address, so the same handle is not enough: the
    /// window must still be among the game's children of it.</summary>
    public static Mount Check(IUiControl? currentRoot, nint hostHandle, nint windowHandle) =>
        currentRoot is null ? Mount.Unknown
        : IsMounted(currentRoot, hostHandle, windowHandle) ? Mount.Live
        : Mount.Gone;

    public static bool IsMounted(IUiControl? currentRoot, nint hostHandle, nint windowHandle) =>
        windowHandle != nint.Zero && currentRoot is not null && currentRoot.NativeHandle == hostHandle
        && currentRoot.Children.Any(c => c.NativeHandle == windowHandle);
}
