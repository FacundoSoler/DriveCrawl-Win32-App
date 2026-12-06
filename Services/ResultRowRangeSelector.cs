namespace DriveCrawl_Win32_App.Services
{
    /// <summary>
    /// Sets the Select checkbox on a contiguous range of result rows, the way Shift extends a selection in Explorer.
    /// Callers pass the rows in display order on every call, so a column sort between calls is respected.
    /// </summary>
    internal sealed class ResultRowRangeSelector
    {
        // Lets the user shrink the range by reversing direction without losing boxes they had ticked by hand.
        private readonly Dictionary<FileViewModel, bool> _selectStatesBeforeRange = new(ReferenceEqualityComparer.Instance);
        private FileViewModel? _rangeAnchorRow;
        private FileViewModel? _rangeEndRow;
        private bool _rangeSelectState;

        public void StartRangeAtRow(FileViewModel anchorRow, bool rangeSelectState)
        {
            _rangeAnchorRow = anchorRow;
            _rangeEndRow = anchorRow;
            _rangeSelectState = rangeSelectState;
            _selectStatesBeforeRange.Clear();
        }

        public void ForgetRange()
        {
            _rangeAnchorRow = null;
            _rangeEndRow = null;
            _selectStatesBeforeRange.Clear();
        }

        /// <returns>The row the range now ends on, or null when there are no rows.</returns>
        public FileViewModel? ExtendRangeOneRowFromCurrentRow(IReadOnlyList<FileViewModel> rowsInDisplayOrder, FileViewModel? currentRow, bool moveDown)
        {
            if (rowsInDisplayOrder.Count == 0) return null;

            int currentRowIndex = currentRow is null ? -1 : FindRowIndex(rowsInDisplayOrder, currentRow);
            if (currentRowIndex < 0)
            {
                var firstRow = rowsInDisplayOrder[0];
                StartRangeAtRow(firstRow, rangeSelectState: true);
                ExtendRangeToRow(rowsInDisplayOrder, firstRow);
                return firstRow;
            }

            if (!ReferenceEquals(rowsInDisplayOrder[currentRowIndex], _rangeEndRow))
                StartRangeAtRow(rowsInDisplayOrder[currentRowIndex], rangeSelectState: true);

            int nextRowIndex = Math.Clamp(currentRowIndex + (moveDown ? 1 : -1), 0, rowsInDisplayOrder.Count - 1);
            var nextRow = rowsInDisplayOrder[nextRowIndex];
            ExtendRangeToRow(rowsInDisplayOrder, nextRow);
            return nextRow;
        }

        public void ExtendRangeToRow(IReadOnlyList<FileViewModel> rowsInDisplayOrder, FileViewModel targetRow)
        {
            int targetRowIndex = FindRowIndex(rowsInDisplayOrder, targetRow);
            if (targetRowIndex < 0) return;

            int anchorRowIndex = _rangeAnchorRow is null ? -1 : FindRowIndex(rowsInDisplayOrder, _rangeAnchorRow);
            if (anchorRowIndex < 0)
            {
                StartRangeAtRow(targetRow, targetRow.IsSelected);
                return;
            }

            ApplyRangeSelectStateToRowsBetween(rowsInDisplayOrder, Math.Min(anchorRowIndex, targetRowIndex), Math.Max(anchorRowIndex, targetRowIndex));
            _rangeEndRow = targetRow;
        }

        private void ApplyRangeSelectStateToRowsBetween(IReadOnlyList<FileViewModel> rowsInDisplayOrder, int firstRowIndex, int lastRowIndex)
        {
            var rowsInRange = new HashSet<FileViewModel>(ReferenceEqualityComparer.Instance);
            for (int i = firstRowIndex; i <= lastRowIndex; i++)
                rowsInRange.Add(rowsInDisplayOrder[i]);

            RestorePreviousSelectStateOfRowsOutside(rowsInRange);

            foreach (var row in rowsInRange)
            {
                _selectStatesBeforeRange.TryAdd(row, row.IsSelected);
                row.IsSelected = _rangeSelectState;
            }
        }

        private void RestorePreviousSelectStateOfRowsOutside(HashSet<FileViewModel> rowsInRange)
        {
            foreach (var (row, selectStateBeforeRange) in _selectStatesBeforeRange.ToList())
            {
                if (rowsInRange.Contains(row)) continue;

                row.IsSelected = selectStateBeforeRange;
                _selectStatesBeforeRange.Remove(row);
            }
        }

        private static int FindRowIndex(IReadOnlyList<FileViewModel> rowsInDisplayOrder, FileViewModel row)
        {
            for (int i = 0; i < rowsInDisplayOrder.Count; i++)
            {
                if (ReferenceEquals(rowsInDisplayOrder[i], row)) return i;
            }
            return -1;
        }
    }
}
