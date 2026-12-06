using System.Collections;

namespace DriveCrawl_Win32_App.Services
{
    internal static class ShiftArrowRowSelection
    {
        public static void CheckSelectBoxOnCurrentRow(object? currentRow)
        {
            if (currentRow is FileViewModel row)
                row.IsSelected = true;
        }

        public static void ToggleSelectBoxOnRowMovedTo(IList rowsAddedToSelection, bool movedWithShiftArrow)
        {
            if (!movedWithShiftArrow || rowsAddedToSelection.Count != 1 || rowsAddedToSelection[0] is not FileViewModel rowMovedTo) return;

            rowMovedTo.IsSelected = !rowMovedTo.IsSelected;
        }
    }
}
