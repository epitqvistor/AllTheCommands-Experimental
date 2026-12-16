using DualMod.AllTheCommands.Client.Ui;
using LocalExile.Client.Sdk.Engine;
using Xunit;

namespace AllTheCommands.Client.Tests;

public sealed class PanelHostTests
{
    [Fact]
    public void FindRootWalksToTheTopOfTheChain()
    {
        var root = new FakeControl("", 1);
        var mid = root.Add(new FakeControl("ingame_ui_holder", 2));
        var hud = mid.Add(new FakeControl("InGameUI", 3));
        Assert.Same(root, PanelHost.FindRoot(hud));
    }

    [Fact]
    public void FindRootWithoutHudIsNull() => Assert.Null(PanelHost.FindRoot(null));

    [Fact]
    public void FindRootOfAParentlessHudIsTheHud()
    {
        var hud = new FakeControl("InGameUI", 3);
        Assert.Same(hud, PanelHost.FindRoot(hud));
    }

    [Fact]
    public void FindRootGivesUpOnACycle()
    {
        var a = new FakeControl("a", 1);
        var b = new FakeControl("b", 2);
        a.ParentControl = b;
        b.ParentControl = a;
        Assert.Null(PanelHost.FindRoot(a));
    }

    [Fact]
    public void RemoveLeftoversDestroysOnlyMatchingDirectChildren()
    {
        var root = new FakeControl("", 1);
        var hud = root.Add(new FakeControl("InGameUI", 2));
        var stale = root.Add(new FakeControl("all_the_commands_panel", 3));
        var nested = hud.Add(new FakeControl("all_the_commands_panel", 4));

        Assert.Equal(1, PanelHost.RemoveLeftovers(root, "all_the_commands_panel"));
        Assert.True(stale.Destroyed);
        Assert.False(hud.Destroyed);
        Assert.False(nested.Destroyed);
        Assert.DoesNotContain(stale, root.Children);
    }

    [Fact]
    public void RemoveLeftoversWithNoneLeftIsZero()
    {
        var root = new FakeControl("", 1);
        root.Add(new FakeControl("InGameUI", 2));
        Assert.Equal(0, PanelHost.RemoveLeftovers(root, "all_the_commands_panel"));
    }

    [Fact]
    public void IsMountedFollowsTheCurrentRootsChildren()
    {
        var root = new FakeControl("", 1);
        var panel = root.Add(new FakeControl("all_the_commands_panel", 7));
        Assert.True(PanelHost.IsMounted(root, 1, 7));

        panel.Destroy();
        Assert.False(PanelHost.IsMounted(root, 1, 7));
        Assert.False(PanelHost.IsMounted(root, 1, nint.Zero));
    }

    [Fact]
    public void IsMountedIsFalseWhenTheRootChangedOrIsGone()
    {
        var rebuilt = new FakeControl("", 9);
        rebuilt.Add(new FakeControl("all_the_commands_panel", 7));
        Assert.False(PanelHost.IsMounted(rebuilt, 1, 7));
        Assert.False(PanelHost.IsMounted(null, 1, 7));
    }

    [Fact]
    public void CheckSaysGoneWhenTheHudMovedToANewRoot()
    {
        var root = new FakeControl("", 1);
        var hud = root.Add(new FakeControl("InGameUI", 2));
        root.Add(new FakeControl("all_the_commands_panel", 7));
        Assert.Equal(PanelHost.Mount.Live, PanelHost.Check(PanelHost.FindRoot(hud), 1, 7));

        hud.ParentControl = new FakeControl("", 9);
        Assert.Equal(PanelHost.Mount.Gone, PanelHost.Check(PanelHost.FindRoot(hud), 1, 7));
    }

    [Fact]
    public void CheckSaysGoneWhenANewRootReusedTheOldAddress()
    {
        var reused = new FakeControl("", 1); // same handle, rebuilt: the window is not among its children
        var hud = reused.Add(new FakeControl("InGameUI", 2));
        Assert.Equal(PanelHost.Mount.Gone, PanelHost.Check(PanelHost.FindRoot(hud), 1, 7));
    }

    [Fact]
    public void CheckWithoutAHudIsUnknown() =>
        Assert.Equal(PanelHost.Mount.Unknown, PanelHost.Check(PanelHost.FindRoot(null), 1, 7));

    private sealed class FakeControl(string id, nint handle) : IUiControl
    {
        private readonly List<IUiControl> _children = [];

        public FakeControl? ParentControl { get; set; }
        public bool Destroyed { get; private set; }

        public FakeControl Add(FakeControl child)
        {
            child.ParentControl = this;
            _children.Add(child);
            return child;
        }

        public string Id => id;
        public nint NativeHandle => handle;
        public string ControlType => "Frame";
        public string Path => id;
        public bool Visible { get; set; } = true;
        public string Text { get; set; } = "";
        public UiRect Rect => default;
        public bool IsEnabled { get; set; } = true;
        public IUiControl? Parent => ParentControl;
        public IReadOnlyList<IUiControl> Children => _children;
        public IReadOnlyDictionary<string, string> Properties { get; } = new Dictionary<string, string>();

        public void Destroy()
        {
            Destroyed = true;
            ParentControl?._children.Remove(this);
            ParentControl = null;
        }

        public void SetPosition(float x, float y) { }
        public void SetSize(float width, float height) { }
        public void AddChild(IUiControl child) => _children.Add(child);
        public bool RemoveChild(IUiControl child) => _children.Remove(child);
        public string? GetProperty(string name) => null;
        public void SetProperty(string name, string value) { }
        public IUiControl? Find(string idPath) => null;
        public T? Find<T>(string idPath) where T : class, IUiControl => null;
        public T Require<T>(string idPath) where T : class, IUiControl => throw new KeyNotFoundException(idPath);
    }
}
