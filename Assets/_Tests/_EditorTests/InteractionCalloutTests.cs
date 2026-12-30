// AI: Check panel placement near the safe-area boundaries and the lower-right minimap.
using NUnit.Framework;
using UnityEngine;

public sealed class InteractionCalloutTests
{
    private static readonly Rect _safe = new Rect(18, 16, 1884, 1048);
    private static readonly Rect _map = new Rect(1600, 0, 320, 320);
    private static readonly Vector2 _size = new Vector2(340, 200);

    [Test]
    public void PlacesRightByDefaultAndFlipsAtTheRightEdge()
    {
        var middle = InteractionCallout.Position(_safe, _map, new Vector2(960, 540), _size);
        var edge = InteractionCallout.Position(_safe, _map, new Vector2(1850, 540), _size);
        Assert.Greater(middle.xMin, 960f);
        Assert.Less(edge.xMax, 1850f);
    }

    [Test]
    public void KeepsBothSidesInsideTheSafeAreaAndClearOfTheMap()
    {
        foreach (int x in new[] { 18, 100, 960, 1300, 1700, 1902 })
        {
            foreach (int y in new[] { 16, 110, 540, 1064 })
            {
                var box = InteractionCallout.Position(_safe, _map, new Vector2(x, y), _size);
                Assert.GreaterOrEqual(box.xMin, _safe.xMin);
                Assert.LessOrEqual(box.xMax, _safe.xMax);
                Assert.GreaterOrEqual(box.yMin, _safe.yMin);
                Assert.LessOrEqual(box.yMax, _safe.yMax);
                Assert.IsFalse(box.Overlaps(_map), $"Minimap overlap at ({x}, {y})");
            }
        }
    }

    [Test]
    public void TallMenusClearHealthAndMapAcrossAspectRatios()
    {
        foreach (var screen in new[] { new Vector2(1280, 720), new Vector2(1920, 1080), new Vector2(3440, 1440) })
        {
            var safe = InteractionCallout.PanelBounds(new Rect(18, 16, screen.x - 36, screen.y - 32));
            var map = new Rect(screen.x - 320, 0, 320, 320);
            var size = new Vector2(540, safe.height);
            foreach (var point in new[] { safe.min, safe.center, safe.max, new Vector2(safe.xMax, 16) })
            {
                var box = InteractionCallout.Position(safe, map, point, size);
                Assert.IsFalse(box.Overlaps(map));
                Assert.GreaterOrEqual(box.xMin, safe.xMin);
                Assert.LessOrEqual(box.xMax, safe.xMax);
                Assert.GreaterOrEqual(box.yMin, safe.yMin);
                Assert.LessOrEqual(box.yMax, screen.y - 72);
            }
        }
    }

    [Test]
    public void ScrollRevealsWrappedRowsAndStartsOversizedRowsAtTheTop()
    {
        Assert.AreEqual(90f, ChoicePanel.RevealOffset(0f, 180f, 110f, 200f));
        Assert.AreEqual(90f, ChoicePanel.RevealOffset(90f, 110f, 46f, 200f));
        Assert.AreEqual(0f, ChoicePanel.RevealOffset(90f, 0f, 46f, 200f));
        Assert.AreEqual(180f, ChoicePanel.RevealOffset(0f, 180f, 250f, 200f));
    }
}
