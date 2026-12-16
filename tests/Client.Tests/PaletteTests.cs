using DualMod.AllTheCommands.Client.Ui;
using Xunit;

namespace DualMod.AllTheCommands.Client.Tests;

/// <summary>The window is black and red: no colour of the old brown-and-gold palette may be left in a generated .ui.</summary>
public class PaletteTests
{
    private static readonly string[] OldColours =
    [
        "rgb( 226, 190, 126 )", "rgb( 124, 98, 64 )", "rgb( 136, 110, 76 )", "argb( 255, 34, 31, 30 )",
        "argb( 255, 52, 45, 40 )", "argb( 255, 96, 46, 22 )", "argb( 255, 110, 58, 28 )",
    ];

    private static DirectoryInfo UiDirectory()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "AllTheCommands.slnx")))
                return new DirectoryInfo(Path.Combine(dir.FullName, "client", "Metadata", "UI", "Mods", "all-the-commands"));
        throw new DirectoryNotFoundException("AllTheCommands.slnx not found above the test output");
    }

    [Fact]
    public void GeneratedUi_HasNoOldPaletteColours()
    {
        var found = UiDirectory().GetFiles("*.ui")
            .SelectMany(f => OldColours.Where(File.ReadAllText(f.FullName).Contains).Select(c => $"{f.Name}: {c}"))
            .ToList();
        Assert.Empty(found);
    }

    [Fact]
    public void Theme_UsesSpecPalette()
    {
        Assert.Equal("rgb(255, 122, 92)", Theme.Heading);
        Assert.Equal("rgb(255, 246, 238)", Theme.Text);
        Assert.Equal("rgb(255, 211, 107)", Theme.Changed);
    }

    /// <summary>The accent red is for backgrounds (buttons, the current page); as text on black it is too dark.</summary>
    [Fact]
    public void AccentRed_IsNeverATextColour()
    {
        DirectoryInfo src = UiDirectory().Parent!.Parent!.Parent!.Parent!.Parent!.GetDirectories("src")[0];
        var uses = src.GetFiles("*.cs", SearchOption.AllDirectories)
            .Where(f => f.Name != "Theme.cs")
            .SelectMany(f => File.ReadAllLines(f.FullName).Select((line, i) => (f.Name, Line: i + 1, Text: line)))
            .Where(l => System.Text.RegularExpressions.Regex.IsMatch(l.Text, @"Theme\.Accent\b(?!Bright)"))
            .Select(l => $"{l.Name}:{l.Line}")
            .ToList();
        Assert.Empty(uses);
    }
}
