using DriveCrawl.Tests.TestSupport;
using DriveCrawl_Win32_App;
using DriveCrawl_Win32_App.Services;

namespace DriveCrawl.Tests.Search;

public class ResultRowSelectBoxTogglerTests
{
    private static List<FileViewModel> CreateRows(int count) =>
        Enumerable.Range(0, count).Select(i => TestData.ViewModel($"file{i}.mp4")).ToList();

    [Theory]
    [InlineData(true, 2)]
    [InlineData(false, 0)]
    public void ToggleSelectBoxOnAdjacentRow_UncheckedAdjacentRow_ChecksItAndReturnsIt(bool moveDown, int expectedRowIndex)
    {
        var rows = CreateRows(3);

        var adjacentRow = ResultRowSelectBoxToggler.ToggleSelectBoxOnAdjacentRow(rows, currentRowIndex: 1, moveDown);

        adjacentRow.ShouldBeSameAs(rows[expectedRowIndex]);
        rows.Select(r => r.IsSelected).ShouldBe(Enumerable.Range(0, 3).Select(i => i == expectedRowIndex));
    }

    [Fact]
    public void ToggleSelectBoxOnAdjacentRow_CheckedAdjacentRow_UnchecksIt()
    {
        var rows = CreateRows(3);
        rows[2].IsSelected = true;

        ResultRowSelectBoxToggler.ToggleSelectBoxOnAdjacentRow(rows, currentRowIndex: 1, moveDown: true);

        rows[2].IsSelected.ShouldBeFalse();
    }

    [Fact]
    public void ToggleSelectBoxOnAdjacentRow_DoesNotChangeTheCurrentRow()
    {
        var rows = CreateRows(3);
        rows[1].IsSelected = true;

        ResultRowSelectBoxToggler.ToggleSelectBoxOnAdjacentRow(rows, currentRowIndex: 1, moveDown: true);

        rows[1].IsSelected.ShouldBeTrue();
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(2, true)]
    public void ToggleSelectBoxOnAdjacentRow_AtFirstOrLastRow_ReturnsNullAndChangesNothing(int currentRowIndex, bool moveDown)
    {
        var rows = CreateRows(3);

        var adjacentRow = ResultRowSelectBoxToggler.ToggleSelectBoxOnAdjacentRow(rows, currentRowIndex, moveDown);

        adjacentRow.ShouldBeNull();
        rows.ShouldAllBe(r => !r.IsSelected);
    }

    [Fact]
    public void ToggleSelectBoxOnAdjacentRow_NoCurrentRow_ReturnsNullAndChangesNothing()
    {
        var rows = CreateRows(3);

        var adjacentRow = ResultRowSelectBoxToggler.ToggleSelectBoxOnAdjacentRow(rows, currentRowIndex: -1, moveDown: true);

        adjacentRow.ShouldBeNull();
        rows.ShouldAllBe(r => !r.IsSelected);
    }
}
