namespace DriveCrawl_Win32_App.Services
{
    internal static class ResultRowSelectBoxToggler
    {
        /// <returns>The row moved to, or null when the current row is already the first or last row.</returns>
        public static FileViewModel? ToggleSelectBoxOnAdjacentRow(IReadOnlyList<FileViewModel> rowsInDisplayOrder, int currentRowIndex, bool moveDown)
        {
            int adjacentRowIndex = currentRowIndex + (moveDown ? 1 : -1);
            if (currentRowIndex < 0 || adjacentRowIndex < 0 || adjacentRowIndex >= rowsInDisplayOrder.Count) return null;

            var adjacentRow = rowsInDisplayOrder[adjacentRowIndex];
            adjacentRow.IsSelected = !adjacentRow.IsSelected;
            return adjacentRow;
        }
    }
}
