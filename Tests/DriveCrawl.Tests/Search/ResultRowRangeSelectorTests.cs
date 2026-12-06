using DriveCrawl.Tests.TestSupport;
using DriveCrawl_Win32_App;
using DriveCrawl_Win32_App.Services;

namespace DriveCrawl.Tests.Search;

public class ResultRowRangeSelectorTests
{
    private readonly ResultRowRangeSelector _selector = new();

    private static List<FileViewModel> CreateRows(int count) =>
        Enumerable.Range(0, count).Select(i => TestData.ViewModel($"file{i}.mp4")).ToList();

    private static bool[] GetSelectStates(List<FileViewModel> rows) => rows.Select(r => r.IsSelected).ToArray();

    [Fact]
    public void ExtendRangeOneRowFromCurrentRow_Down_TicksCurrentAndNextRowAndReturnsNext()
    {
        var rows = CreateRows(4);

        var target = _selector.ExtendRangeOneRowFromCurrentRow(rows, rows[1], moveDown: true);

        target.ShouldBeSameAs(rows[2]);
        GetSelectStates(rows).ShouldBe(new[] { false, true, true, false });
    }

    [Fact]
    public void ExtendRangeOneRowFromCurrentRow_RepeatedDown_KeepsTickingEachNewRow()
    {
        var rows = CreateRows(5);

        var current = _selector.ExtendRangeOneRowFromCurrentRow(rows, rows[0], moveDown: true);
        current = _selector.ExtendRangeOneRowFromCurrentRow(rows, current, moveDown: true);
        _selector.ExtendRangeOneRowFromCurrentRow(rows, current, moveDown: true);

        GetSelectStates(rows).ShouldBe(new[] { true, true, true, true, false });
    }

    [Fact]
    public void ExtendRangeOneRowFromCurrentRow_Up_TicksRowsAboveTheAnchor()
    {
        var rows = CreateRows(4);

        var current = _selector.ExtendRangeOneRowFromCurrentRow(rows, rows[3], moveDown: false);
        _selector.ExtendRangeOneRowFromCurrentRow(rows, current, moveDown: false);

        GetSelectStates(rows).ShouldBe(new[] { false, true, true, true });
    }

    [Fact]
    public void ExtendRangeOneRowFromCurrentRow_ReversingDirection_UnticksRowsLeavingTheRange()
    {
        var rows = CreateRows(4);

        var current = _selector.ExtendRangeOneRowFromCurrentRow(rows, rows[0], moveDown: true);
        current = _selector.ExtendRangeOneRowFromCurrentRow(rows, current, moveDown: true);
        current = _selector.ExtendRangeOneRowFromCurrentRow(rows, current, moveDown: false);

        current.ShouldBeSameAs(rows[1]);
        GetSelectStates(rows).ShouldBe(new[] { true, true, false, false });
    }

    [Fact]
    public void ExtendRangeOneRowFromCurrentRow_ReversingPastAHandTickedRow_KeepsItTicked()
    {
        var rows = CreateRows(4);
        rows[2].IsSelected = true;

        var current = _selector.ExtendRangeOneRowFromCurrentRow(rows, rows[0], moveDown: true);
        current = _selector.ExtendRangeOneRowFromCurrentRow(rows, current, moveDown: true);
        current = _selector.ExtendRangeOneRowFromCurrentRow(rows, current, moveDown: true);
        _selector.ExtendRangeOneRowFromCurrentRow(rows, current, moveDown: false);
        _selector.ExtendRangeOneRowFromCurrentRow(rows, rows[2], moveDown: false);

        GetSelectStates(rows).ShouldBe(new[] { true, true, true, false });
    }

    [Fact]
    public void ExtendRangeOneRowFromCurrentRow_FromARowOtherThanTheRangeEnd_StartsANewRange()
    {
        var rows = CreateRows(6);
        _selector.ExtendRangeOneRowFromCurrentRow(rows, rows[0], moveDown: true);

        _selector.ExtendRangeOneRowFromCurrentRow(rows, rows[3], moveDown: true);

        GetSelectStates(rows).ShouldBe(new[] { true, true, false, true, true, false });
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(2, true)]
    public void ExtendRangeOneRowFromCurrentRow_AtTheEdge_StaysOnTheEdgeRow(int edge, bool moveDown)
    {
        var rows = CreateRows(3);

        var target = _selector.ExtendRangeOneRowFromCurrentRow(rows, rows[edge], moveDown);

        target.ShouldBeSameAs(rows[edge]);
        rows[edge].IsSelected.ShouldBeTrue();
        rows.Count(r => r.IsSelected).ShouldBe(1);
    }

    [Fact]
    public void ExtendRangeOneRowFromCurrentRow_WithNoCurrentRow_TicksTheFirstRowOnly()
    {
        var rows = CreateRows(3);

        var target = _selector.ExtendRangeOneRowFromCurrentRow(rows, currentRow: null, moveDown: true);

        target.ShouldBeSameAs(rows[0]);
        GetSelectStates(rows).ShouldBe(new[] { true, false, false });
    }

    [Fact]
    public void ExtendRangeOneRowFromCurrentRow_CurrentRowNotInTheList_TicksTheFirstRowOnly()
    {
        var rows = CreateRows(3);

        var target = _selector.ExtendRangeOneRowFromCurrentRow(rows, TestData.ViewModel("gone.mp4"), moveDown: true);

        target.ShouldBeSameAs(rows[0]);
        GetSelectStates(rows).ShouldBe(new[] { true, false, false });
    }

    [Fact]
    public void ExtendRangeOneRowFromCurrentRow_NoRows_ReturnsNull()
    {
        _selector.ExtendRangeOneRowFromCurrentRow(new List<FileViewModel>(), currentRow: null, moveDown: true).ShouldBeNull();
    }

    [Fact]
    public void ExtendRangeToRow_AfterAnchorTicked_TicksEveryRowBetween()
    {
        var rows = CreateRows(6);
        rows[1].IsSelected = true;
        _selector.StartRangeAtRow(rows[1], rangeSelectState: true);

        _selector.ExtendRangeToRow(rows, rows[4]);

        GetSelectStates(rows).ShouldBe(new[] { false, true, true, true, true, false });
    }

    [Fact]
    public void ExtendRangeToRow_AfterAnchorUnticked_UnticksEveryRowBetween()
    {
        var rows = CreateRows(4);
        rows.ForEach(r => r.IsSelected = true);
        rows[3].IsSelected = false;
        _selector.StartRangeAtRow(rows[3], rangeSelectState: false);

        _selector.ExtendRangeToRow(rows, rows[1]);

        GetSelectStates(rows).ShouldBe(new[] { true, false, false, false });
    }

    [Fact]
    public void ExtendRangeToRow_WithoutAnchor_MakesTargetTheAnchorAndChangesNothing()
    {
        var rows = CreateRows(4);
        rows[2].IsSelected = true;

        _selector.ExtendRangeToRow(rows, rows[2]);
        _selector.ExtendRangeToRow(rows, rows[0]);

        GetSelectStates(rows).ShouldBe(new[] { true, true, true, false });
    }

    [Fact]
    public void ExtendRangeToRow_AnchorRemovedFromList_MakesTargetTheNewAnchor()
    {
        var rows = CreateRows(4);
        var removed = TestData.ViewModel("deleted.mp4");
        _selector.StartRangeAtRow(removed, rangeSelectState: true);

        _selector.ExtendRangeToRow(rows, rows[3]);

        GetSelectStates(rows).ShouldBe(new[] { false, false, false, false });
    }

    [Fact]
    public void ExtendRangeToRow_AfterRowsAreResorted_UsesTheNewOrder()
    {
        var rows = CreateRows(4);
        rows[0].IsSelected = true;
        _selector.StartRangeAtRow(rows[0], rangeSelectState: true);
        var resorted = new List<FileViewModel> { rows[3], rows[0], rows[2], rows[1] };

        _selector.ExtendRangeToRow(resorted, rows[2]);

        GetSelectStates(rows).ShouldBe(new[] { true, false, true, false });
    }

    [Fact]
    public void ForgetRange_ThenExtendingToARow_ChangesNoRows()
    {
        var rows = CreateRows(4);
        _selector.StartRangeAtRow(rows[0], rangeSelectState: true);

        _selector.ForgetRange();
        _selector.ExtendRangeToRow(rows, rows[3]);

        GetSelectStates(rows).ShouldBe(new[] { false, false, false, false });
    }
}
