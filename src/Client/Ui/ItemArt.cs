using System.Globalization;
using System.Text;
using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace DualMod.AllTheCommands.Client.Ui;

/// <summary>
/// Shows an item's inventory art. <c>IPicture.SetTexture</c> finds an image only by its name in the game's sprite list,
/// which has no item art; a .ui's <c>source_texture</c> takes the texture's own path, as the game's credits do. So each art
/// at each size gets a small .ui, made here and served to the game from memory.
/// </summary>
public static class ItemArt
{
    private const string Folder = "Metadata/UI/Mods/all-the-commands/Items/";
    private const string Flasks = "Art/2DItems/Flasks/";

    /// <summary>The flasks folder's only textures that are one picture, with the tinctures (...Sap); the others are a sheet
    /// (see <see cref="Layout"/>).</summary>
    private static readonly HashSet<string> WholeFlasks = new(StringComparer.OrdinalIgnoreCase)
    {
        "UniqueAshbark", "UniqueIronwood", "UniqueOakbranch", "UniquePrismatic", "UniqueSporebloom",
    };

    private static readonly HashSet<string> Served = [];
    private static IClientContext? _context;

    public static void Initialize(IClientContext context) => _context = context;

    public static void Shutdown()
    {
        _context = null; // the files themselves go with the mod
        Served.Clear();
    }

    /// <summary>Puts the art in the middle of <paramref name="host"/>; close the window before the host goes. Null when the
    /// path is no item art or the game does not load it.</summary>
    public static IUiWindow? Show(IUiControl host, string art, float width, float height)
    {
        if (_context is not { } context || !IsItemArt(art)) return null;
        int w = Math.Max(1, (int)MathF.Round(width)), h = Math.Max(1, (int)MathF.Round(height));
        string path = UiPath(art, w, h);
        try
        {
            if (Served.Add(path)) context.Game.Files.RegisterVirtualTextFile(path, Layout(art, w, h));
            IUiWindow window = context.Game.Ui.CreateWindowInto(host, path, null);
            if (window.NativeHandle == nint.Zero)
            {
                window.Dispose();
                return null;
            }
            window.SetSize(w, h);
            window.SetPosition(0f, 0f); // from the middle of the host
            return window;
        }
        catch (Exception ex)
        {
            context.Logger.Warn($"The art '{art}' could not be shown: {ex.Message}");
            return null;
        }
    }

    /// <summary>A path from the item tables: the server sends it, and it goes into a .ui's quotes. Not a gem's: most of those
    /// are sheets of three pictures, and nothing but the texture itself says which.</summary>
    public static bool IsItemArt(string art) => !art.StartsWith("Art/2DItems/Gems/", StringComparison.OrdinalIgnoreCase)
        && art.StartsWith("Art/2DItems/", StringComparison.OrdinalIgnoreCase)
        && art.EndsWith(".dds", StringComparison.OrdinalIgnoreCase) && !art.Contains("..", StringComparison.Ordinal)
        && art.All(c => char.IsAsciiLetterOrDigit(c) || "/_-.' ()".Contains(c));

    public static string UiPath(string art, int width, int height)
    {
        var name = new StringBuilder();
        foreach (char c in art["Art/2DItems/".Length..^".dds".Length].ToLowerInvariant())
            name.Append(char.IsAsciiLetterOrDigit(c) ? c.ToString() : $"_{(int)c:x}");
        return string.Create(CultureInfo.InvariantCulture, $"{Folder}{name}_{width}x{height}.ui");
    }

    /// <summary>Whether the texture is three pictures side by side: the glass, its shade and what is in it.</summary>
    public static bool IsFlaskSheet(string art) => art.StartsWith(Flasks, StringComparison.OrdinalIgnoreCase)
        && !art.EndsWith("Sap.dds", StringComparison.OrdinalIgnoreCase) && !WholeFlasks.Contains(art[Flasks.Length..^".dds".Length]);

    public static string Layout(string art, int width, int height)
    {
        var text = new StringBuilder();
        text.Append(CultureInfo.InvariantCulture, $"// All The Commands - an item's art\n\n<DEFINITIONS>\n\nbegin Frame\n\tid = item_art;\n\tlocation = 0, 0;\n\tsize = {width}, {height};\n\tclip = true;\n\tmouse_enabled = false;\n");
        // A flask is drawn from its sheet as the game does, the glass last: each picture is the whole sheet, moved so that
        // the frame shows one part of it.
        int[] parts = IsFlaskSheet(art) ? [1, 2, 0] : [0];
        for (int i = 0; i < parts.Length; i++)
            text.Append(CultureInfo.InvariantCulture, $"\n\tbegin Picture\n\t\tid = item_art_{i};\n\t\tsource_texture = \"{art}\";\n\t\tlocation = {-parts[i] * width}, 0;\n\t\tsize = {parts.Length * width}, {height};\n\t\tmouse_enabled = false;\n\tend\n");
        return text.Append("end\n").ToString();
    }
}
