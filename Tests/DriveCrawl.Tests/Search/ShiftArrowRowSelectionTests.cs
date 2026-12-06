using DriveCrawl.Tests.TestSupport;
using DriveCrawl_Win32_App;
using DriveCrawl_Win32_App.Services;

namespace DriveCrawl.Tests.Search;

// Each call mirrors one grid event: pressing Shift on a row, or the grid moving its highlight one row with Shift+Up/Down.
public class ShiftArrowRowSelectionTests
{
    private readonly List<FileViewModel> _rows =
        Enumerable.Range(0, 6).Select(i => TestData.ViewModel($"file{i}.mp4")).ToList();
    private FileViewModel? _startRow;
    private int _currentRowIndex;

    private void PressShiftOnRow(int rowIndex)
    {
        _startRow = _rows[rowIndex];
        _currentRowIndex = rowIndex;
        ShiftArrowRowSelection.CheckSelectBoxOnStartRow(_startRow);
    }

    private void MoveWithShiftArrowTo(int rowIndex)
    {
        ShiftArrowRowSelection.UpdateSelectBoxesAfterShiftArrowMove(_rows, _startRow, new[] { _rows[_currentRowIndex] }, new[] { _rows[rowIndex] });
        _currentRowIndex = rowIndex;
    }

    private bool[] GetSelectBoxStates() => _rows.Select(r => r.IsSelected).ToArray();

    [Fact]
    public void UpdateSelectBoxesAfterShiftArrowMove_DownFromSecondToFifthRow_ChecksSecondToFifthRows()
    {
        PressShiftOnRow(1);
        MoveWithShiftArrowTo(2);
        MoveWithShiftArrowTo(3);
        MoveWithShiftArrowTo(4);

        GetSelectBoxStates().ShouldBe(new[] { false, true, true, true, true, false });
    }

    [Fact]
    public void UpdateSelectBoxesAfterShiftArrowMove_ReversingAtFifthRow_UnchecksFifthRowFirst()
    {
        PressShiftOnRow(1);
        MoveWithShiftArrowTo(2);
        MoveWithShiftArrowTo(3);
        MoveWithShiftArrowTo(4);

        MoveWithShiftArrowTo(3);

        GetSelectBoxStates().ShouldBe(new[] { false, true, true, true, false, false });
    }

    [Fact]
    public void UpdateSelectBoxesAfterShiftArrowMove_ReversingBackToStartRow_LeavesOnlyStartRowChecked()
    {
        PressShiftOnRow(1);
        MoveWithShiftArrowTo(2);
        MoveWithShiftArrowTo(3);
        MoveWithShiftArrowTo(4);

        MoveWithShiftArrowTo(3);
        MoveWithShiftArrowTo(2);
        MoveWithShiftArrowTo(1);

        GetSelectBoxStates().ShouldBe(new[] { false, true, false, false, false, false });
    }

    [Fact]
    public void UpdateSelectBoxesAfterShiftArrowMove_UpFromFourthRow_ChecksSecondToFourthRows()
    {
        PressShiftOnRow(3);
        MoveWithShiftArrowTo(2);
        MoveWithShiftArrowTo(1);

        GetSelectBoxStates().ShouldBe(new[] { false, true, true, true, false, false });
    }

    [Fact]
    public void UpdateSelectBoxesAfterShiftArrowMove_CrossingTheStartRow_ChecksTheOtherSide()
    {
        PressShiftOnRow(2);
        MoveWithShiftArrowTo(3);
        MoveWithShiftArrowTo(2);
        MoveWithShiftArrowTo(1);

        GetSelectBoxStates().ShouldBe(new[] { false, true, true, false, false, false });
    }

    [Fact]
    public void UpdateSelectBoxesAfterShiftArrowMove_ExtendingOntoAnAlreadyCheckedRow_KeepsBothChecked()
    {
        _rows[3].IsSelected = true;

        PressShiftOnRow(1);
        MoveWithShiftArrowTo(2);
        MoveWithShiftArrowTo(3);

        GetSelectBoxStates().ShouldBe(new[] { false, true, true, true, false, false });
    }

    [Fact]
    public void UpdateSelectBoxesAfterShiftArrowMove_NoRowHighlightedBefore_ChangesNothing()
    {
        ShiftArrowRowSelection.UpdateSelectBoxesAfterShiftArrowMove(_rows, startRow: null, Array.Empty<FileViewModel>(), new[] { _rows[0] });

        GetSelectBoxStates().ShouldAllBe(isChecked => !isChecked);
    }

    [Fact]
    public void UpdateSelectBoxesAfterShiftArrowMove_NoStartRow_ExtendsFromTheRowLeft()
    {
        ShiftArrowRowSelection.UpdateSelectBoxesAfterShiftArrowMove(_rows, startRow: null, new[] { _rows[1] }, new[] { _rows[2] });

        GetSelectBoxStates().ShouldBe(new[] { false, false, true, false, false, false });
    }

    [Fact]
    public void CheckSelectBoxOnStartRow_NoRowHighlighted_DoesNotThrow()
    {
        Should.NotThrow(() => ShiftArrowRowSelection.CheckSelectBoxOnStartRow(null));
    }
}
