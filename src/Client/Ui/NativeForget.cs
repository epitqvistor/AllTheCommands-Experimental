using System.Collections;
using System.Reflection;

namespace DualMod.AllTheCommands.Client.Ui;

/// <summary>
/// Lets LECE close a window whose native controls the game already freed, without any native call: every wrapper in
/// the tree gets a zero native handle first, so Close/Destroy (now, at mod unload when LECE disposes what the mod
/// created, or from a page) only drops managed state and native event tokens. This is what LECE 1.6.0 does for its own
/// slot windows (ScreensService.ForgetNativeWindow); mods get no public API for it, so it goes through the same
/// internal members (UiControlNode.NativeControlHandle, MutableChildren), present in LECE 1.4.1 to 1.6.11.
/// </summary>
public static class NativeForget
{
    private const BindingFlags Members = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

    /// <summary>Zeroes the native handle of <paramref name="control"/> and of every control under it. False (nothing
    /// changed) when the wrapper is not one LECE builds this way.</summary>
    public static bool ClearHandles(object control)
    {
        ArgumentNullException.ThrowIfNull(control);
        if (Handle(control.GetType()) is not { } handle || Children(control.GetType()) is not { } children) return false;
        var seen = new HashSet<object>(ReferenceEqualityComparer.Instance);
        Clear(control, handle, children, seen);
        return true;
    }

    private static void Clear(object node, PropertyInfo handle, PropertyInfo children, HashSet<object> seen)
    {
        if (!seen.Add(node)) return;
        handle.SetValue(node, nint.Zero);
        if (children.GetValue(node) is not IEnumerable list) return;
        foreach (object? child in list.Cast<object?>().ToArray())
            if (child is not null && Handle(child.GetType()) is { } h && Children(child.GetType()) is { } c)
                Clear(child, h, c, seen);
    }

    private static PropertyInfo? Handle(Type type) =>
        type.GetProperty("NativeControlHandle", Members) is { PropertyType: var t, CanWrite: true } p && t == typeof(nint) ? p : null;

    private static PropertyInfo? Children(Type type) =>
        type.GetProperty("MutableChildren", Members) is { CanRead: true } p && typeof(IEnumerable).IsAssignableFrom(p.PropertyType) ? p : null;
}
