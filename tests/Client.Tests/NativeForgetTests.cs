using DualMod.AllTheCommands.Client.Ui;
using Xunit;

namespace AllTheCommands.Client.Tests;

public sealed class NativeForgetTests
{
    // Shaped like LECE's UiControlNode: internal handle and child list.
    private sealed class Node(nint handle)
    {
        internal nint NativeControlHandle { get; set; } = handle;
        internal List<Node> MutableChildren { get; } = [];
    }

    private sealed class Other
    {
        public nint NativeHandle => 7;
    }

    [Fact]
    public void ClearsTheWholeTree()
    {
        var root = new Node(1);
        var child = new Node(2);
        var grandchild = new Node(3);
        root.MutableChildren.Add(child);
        child.MutableChildren.Add(grandchild);
        child.MutableChildren.Add(root); // a cycle must not loop

        Assert.True(NativeForget.ClearHandles(root));

        Assert.Equal(0, root.NativeControlHandle);
        Assert.Equal(0, child.NativeControlHandle);
        Assert.Equal(0, grandchild.NativeControlHandle);
    }

    [Fact]
    public void LeavesUnknownWrappersAlone() => Assert.False(NativeForget.ClearHandles(new Other()));
}
