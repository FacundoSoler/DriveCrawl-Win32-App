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

        // The highlight moving farther from the start row extends the selection; moving back toward it shrinks the selection from its far end.
        public static void ApplyMultipleRowsSelection(IList rowsInDisplayOrder, object? startRow, IList previouslyHighlightedRows, IList newlyHighlightedRows)
        {
            if (previouslyHighlightedRows.Count != 1 || newlyHighlightedRows.Count != 1
                || previouslyHighlightedRows[0] is not FileViewModel previouslyHighlightedRow
                || newlyHighlightedRows[0] is not FileViewModel newlyHighlightedRow) return;

            int previouslyHighlightedRowIndex = rowsInDisplayOrder.IndexOf(previouslyHighlightedRow);
            int newlyHighlightedRowIndex = rowsInDisplayOrder.IndexOf(newlyHighlightedRow);
            int startRowIndex = startRow is null ? -1 : rowsInDisplayOrder.IndexOf(startRow);
            if (startRowIndex < 0) startRowIndex = previouslyHighlightedRowIndex;

            bool isExtendingSelection = Math.Abs(newlyHighlightedRowIndex - startRowIndex) > Math.Abs(previouslyHighlightedRowIndex - startRowIndex);
            if (isExtendingSelection)
                newlyHighlightedRow.IsSelected = true;
            else
                previouslyHighlightedRow.IsSelected = false;
        }
    }
}
