using DriveCrawl.Tests.TestSupport;
using DriveCrawl_Win32_App;
using DriveCrawl_Win32_App.Services;

namespace DriveCrawl.Tests.Search;

public class CheckedRangeSelectorTests
{
    private readonly CheckedRangeSelector _selector = new();

    private static List<FileViewModel> Rows(int count) =>
        Enumerable.Range(0, count).Select(i => TestData.ViewModel($"file{i}.mp4")).ToList();

    private static bool[] States(List<FileViewModel> rows) => rows.Select(r => r.IsSelected).ToArray();

    [Fact]
    public void ExtendOneRow_Down_TicksCurrentAndNextRowAndReturnsNext()
    {
        var rows = Rows(4);

        var target = _selector.ExtendOneRow(rows, rows[1], downwards: true);

        target.ShouldBeSameAs(rows[2]);
        States(rows).ShouldBe(new[] { false, true, true, false });
    }

    [Fact]
    public void ExtendOneRow_RepeatedDown_KeepsTickingEachNewRow()
    {
        var rows = Rows(5);

        var current = _selector.ExtendOneRow(rows, rows[0], downwards: true);
        current = _selector.ExtendOneRow(rows, current, downwards: true);
        _selector.ExtendOneRow(rows, current, downwards: true);

        States(rows).ShouldBe(new[] { true, true, true, true, false });
    }

    [Fact]
    public void ExtendOneRow_Up_TicksRowsAboveTheAnchor()
    {
        var rows = Rows(4);

        var current = _selector.ExtendOneRow(rows, rows[3], downwards: false);
        _selector.ExtendOneRow(rows, current, downwards: false);

        States(rows).ShouldBe(new[] { false, true, true, true });
    }

    [Fact]
    public void ExtendOneRow_ReversingDirection_UnticksRowsLeavingTheRange()
    {
        var rows = Rows(4);

        var current = _selector.ExtendOneRow(rows, rows[0], downwards: true);
        current = _selector.ExtendOneRow(rows, current, downwards: true);
        current = _selector.ExtendOneRow(rows, current, downwards: false);

        current.ShouldBeSameAs(rows[1]);
        States(rows).ShouldBe(new[] { true, true, false, false });
    }

    [Fact]
    public void ExtendOneRow_ReversingPastAHandTickedRow_KeepsItTicked()
    {
        var rows = Rows(4);
        rows[2].IsSelected = true;

        var current = _selector.ExtendOneRow(rows, rows[0], downwards: true);
        current = _selector.ExtendOneRow(rows, current, downwards: true);
        current = _selector.ExtendOneRow(rows, current, downwards: true);
        _selector.ExtendOneRow(rows, current, downwards: false);
        _selector.ExtendOneRow(rows, rows[2], downwards: false);

        States(rows).ShouldBe(new[] { true, true, true, false });
    }

    [Fact]
    public void ExtendOneRow_FromARowOtherThanTheLastExtent_StartsANewRange()
    {
        var rows = Rows(6);
        _selector.ExtendOneRow(rows, rows[0], downwards: true);

        _selector.ExtendOneRow(rows, rows[3], downwards: true);

        States(rows).ShouldBe(new[] { true, true, false, true, true, false });
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(2, true)]
    public void ExtendOneRow_AtTheEdge_StaysOnTheEdgeRow(int edge, bool downwards)
    {
        var rows = Rows(3);

        var target = _selector.ExtendOneRow(rows, rows[edge], downwards);

        target.ShouldBeSameAs(rows[edge]);
        rows[edge].IsSelected.ShouldBeTrue();
        rows.Count(r => r.IsSelected).ShouldBe(1);
    }

    [Fact]
    public void ExtendOneRow_WithNoCurrentRow_TicksTheFirstRowOnly()
    {
        var rows = Rows(3);

        var target = _selector.ExtendOneRow(rows, current: null, downwards: true);

        target.ShouldBeSameAs(rows[0]);
        States(rows).ShouldBe(new[] { true, false, false });
    }

    [Fact]
    public void ExtendOneRow_CurrentRowNotInTheList_TicksTheFirstRowOnly()
    {
        var rows = Rows(3);

        var target = _selector.ExtendOneRow(rows, TestData.ViewModel("gone.mp4"), downwards: true);

        target.ShouldBeSameAs(rows[0]);
        States(rows).ShouldBe(new[] { true, false, false });
    }

    [Fact]
    public void ExtendOneRow_NoRows_ReturnsNull()
    {
        _selector.ExtendOneRow(new List<FileViewModel>(), current: null, downwards: true).ShouldBeNull();
    }

    [Fact]
    public void ExtendTo_AfterAnchorTicked_TicksEveryRowBetween()
    {
        var rows = Rows(6);
        rows[1].IsSelected = true;
        _selector.StartAt(rows[1], rangeState: true);

        _selector.ExtendTo(rows, rows[4]);

        States(rows).ShouldBe(new[] { false, true, true, true, true, false });
    }

    [Fact]
    public void ExtendTo_AfterAnchorUnticked_UnticksEveryRowBetween()
    {
        var rows = Rows(4);
        rows.ForEach(r => r.IsSelected = true);
        rows[3].IsSelected = false;
        _selector.StartAt(rows[3], rangeState: false);

        _selector.ExtendTo(rows, rows[1]);

        States(rows).ShouldBe(new[] { true, false, false, false });
    }

    [Fact]
    public void ExtendTo_WithoutAnchor_MakesTargetTheAnchorAndChangesNothing()
    {
        var rows = Rows(4);
        rows[2].IsSelected = true;

        _selector.ExtendTo(rows, rows[2]);
        _selector.ExtendTo(rows, rows[0]);

        States(rows).ShouldBe(new[] { true, true, true, false });
    }

    [Fact]
    public void ExtendTo_AnchorRemovedFromList_MakesTargetTheNewAnchor()
    {
        var rows = Rows(4);
        var removed = TestData.ViewModel("deleted.mp4");
        _selector.StartAt(removed, rangeState: true);

        _selector.ExtendTo(rows, rows[3]);

        States(rows).ShouldBe(new[] { false, false, false, false });
    }

    [Fact]
    public void ExtendTo_AfterRowsAreResorted_UsesTheNewOrder()
    {
        var rows = Rows(4);
        rows[0].IsSelected = true;
        _selector.StartAt(rows[0], rangeState: true);
        var resorted = new List<FileViewModel> { rows[3], rows[0], rows[2], rows[1] };

        _selector.ExtendTo(resorted, rows[2]);

        States(rows).ShouldBe(new[] { true, false, true, false });
    }

    [Fact]
    public void Clear_ForgetsTheAnchor()
    {
        var rows = Rows(4);
        _selector.StartAt(rows[0], rangeState: true);

        _selector.Clear();
        _selector.ExtendTo(rows, rows[3]);

        States(rows).ShouldBe(new[] { false, false, false, false });
    }
}
