using DriveCrawl.Tests.TestSupport;
using DriveCrawl_Win32_App;
using DriveCrawl_Win32_App.Services;

namespace DriveCrawl.Tests.Search;

// Each call mirrors one grid event: pressing Shift on the current row, or the grid moving its selection to the next row.
public class ShiftArrowRowSelectionTests
{
    private readonly List<FileViewModel> _rows =
        Enumerable.Range(0, 5).Select(i => TestData.ViewModel($"file{i}.mp4")).ToList();

    private void MoveWithShiftArrowTo(int rowIndex) =>
        ShiftArrowRowSelection.ToggleSelectBoxOnRowMovedTo(new[] { _rows[rowIndex] }, movedWithShiftArrow: true);

    private bool[] GetSelectBoxStates() => _rows.Select(r => r.IsSelected).ToArray();

    [Fact]
    public void ToggleSelectBoxOnRowMovedTo_ShiftDownTwiceFromSecondRow_ChecksSecondToFourthRows()
    {
        ShiftArrowRowSelection.CheckSelectBoxOnCurrentRow(_rows[1]);
        MoveWithShiftArrowTo(2);
        MoveWithShiftArrowTo(3);

        GetSelectBoxStates().ShouldBe(new[] { false, true, true, true, false });
    }

    [Fact]
    public void ToggleSelectBoxOnRowMovedTo_ShiftUpTwiceFromFourthRow_ChecksSecondToFourthRows()
    {
        ShiftArrowRowSelection.CheckSelectBoxOnCurrentRow(_rows[3]);
        MoveWithShiftArrowTo(2);
        MoveWithShiftArrowTo(1);

        GetSelectBoxStates().ShouldBe(new[] { false, true, true, true, false });
    }

    [Fact]
    public void ToggleSelectBoxOnRowMovedTo_AlreadyCheckedRow_UnchecksIt()
    {
        _rows[2].IsSelected = true;

        ShiftArrowRowSelection.CheckSelectBoxOnCurrentRow(_rows[1]);
        MoveWithShiftArrowTo(2);

        GetSelectBoxStates().ShouldBe(new[] { false, true, false, false, false });
    }

    [Fact]
    public void ToggleSelectBoxOnRowMovedTo_WithoutShiftArrow_ChangesNothing()
    {
        ShiftArrowRowSelection.ToggleSelectBoxOnRowMovedTo(new[] { _rows[2] }, movedWithShiftArrow: false);

        GetSelectBoxStates().ShouldAllBe(isChecked => !isChecked);
    }

    [Fact]
    public void ToggleSelectBoxOnRowMovedTo_SelectionCleared_ChangesNothing()
    {
        ShiftArrowRowSelection.ToggleSelectBoxOnRowMovedTo(Array.Empty<FileViewModel>(), movedWithShiftArrow: true);

        GetSelectBoxStates().ShouldAllBe(isChecked => !isChecked);
    }

    [Fact]
    public void CheckSelectBoxOnCurrentRow_NoCurrentRow_DoesNotThrow()
    {
        Should.NotThrow(() => ShiftArrowRowSelection.CheckSelectBoxOnCurrentRow(null));
    }
}
