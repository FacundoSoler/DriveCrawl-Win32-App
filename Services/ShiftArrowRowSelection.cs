using System.Collections;

namespace DriveCrawl_Win32_App.Services
{
    internal static class ShiftArrowRowSelection
    {
        public static void CheckSelectBoxOnStartRow(object? startRow)
        {
            if (startRow is FileViewModel row)
                row.IsSelected = true;
        }

        // Moving away from the start row grows the checked run; moving back toward it shrinks the run from its far end.
        public static void UpdateSelectBoxesAfterShiftArrowMove(IList rowsInDisplayOrder, object? startRow, IList rowsLeft, IList rowsLanded)
        {
            if (rowsLeft.Count != 1 || rowsLanded.Count != 1
                || rowsLeft[0] is not FileViewModel rowLeft || rowsLanded[0] is not FileViewModel rowLanded) return;

            int rowLeftIndex = rowsInDisplayOrder.IndexOf(rowLeft);
            int startRowIndex = startRow is null ? -1 : rowsInDisplayOrder.IndexOf(startRow);
            if (startRowIndex < 0) startRowIndex = rowLeftIndex;

            bool movedAwayFromStartRow = Math.Abs(rowsInDisplayOrder.IndexOf(rowLanded) - startRowIndex) > Math.Abs(rowLeftIndex - startRowIndex);
            if (movedAwayFromStartRow)
                rowLanded.IsSelected = true;
            else
                rowLeft.IsSelected = false;
        }
    }
}
