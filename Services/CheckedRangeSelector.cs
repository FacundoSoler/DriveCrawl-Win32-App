namespace DriveCrawl_Win32_App.Services
{
    /// <summary>
    /// Ticks the Select box on a contiguous run of result rows, the way Shift extends a selection in Explorer.
    /// Rows are passed in on-screen order on every call, so a column sort between calls is respected.
    /// </summary>
    internal sealed class CheckedRangeSelector
    {
        // Remembering each row's state from before it joined the range lets the user shrink the range
        // by reversing direction without losing boxes they had ticked by hand.
        private readonly Dictionary<FileViewModel, bool> _statesBeforeRange = new(ReferenceEqualityComparer.Instance);
        private FileViewModel? _anchor;
        private FileViewModel? _extent;
        private bool _rangeState;

        public void StartAt(FileViewModel anchor, bool rangeState)
        {
            _anchor = anchor;
            _extent = anchor;
            _rangeState = rangeState;
            _statesBeforeRange.Clear();
        }

        public void Clear()
        {
            _anchor = null;
            _extent = null;
            _statesBeforeRange.Clear();
        }

        /// <summary>
        /// Moves one row up or down from <paramref name="current"/> and ticks every row between the anchor and the new row.
        /// Starts a new range at <paramref name="current"/> unless it is where the previous range ended.
        /// </summary>
        /// <returns>The row that should become current, or null when there are no rows.</returns>
        public FileViewModel? ExtendOneRow(IReadOnlyList<FileViewModel> rows, FileViewModel? current, bool downwards)
        {
            if (rows.Count == 0) return null;

            int currentIndex = current is null ? -1 : IndexOf(rows, current);
            if (currentIndex < 0)
            {
                StartAt(rows[0], rangeState: true);
                ExtendTo(rows, rows[0]);
                return rows[0];
            }

            if (!ReferenceEquals(rows[currentIndex], _extent))
                StartAt(rows[currentIndex], rangeState: true);

            int targetIndex = Math.Clamp(currentIndex + (downwards ? 1 : -1), 0, rows.Count - 1);
            ExtendTo(rows, rows[targetIndex]);
            return rows[targetIndex];
        }

        /// <summary>
        /// Gives every row between the anchor and <paramref name="target"/> the anchor's state.
        /// With no usable anchor, <paramref name="target"/> becomes the anchor and keeps its current state.
        /// </summary>
        public void ExtendTo(IReadOnlyList<FileViewModel> rows, FileViewModel target)
        {
            int targetIndex = IndexOf(rows, target);
            if (targetIndex < 0) return;

            int anchorIndex = _anchor is null ? -1 : IndexOf(rows, _anchor);
            if (anchorIndex < 0)
            {
                StartAt(target, target.IsSelected);
                return;
            }

            ApplyRange(rows, Math.Min(anchorIndex, targetIndex), Math.Max(anchorIndex, targetIndex));
            _extent = target;
        }

        private void ApplyRange(IReadOnlyList<FileViewModel> rows, int first, int last)
        {
            var range = new HashSet<FileViewModel>(ReferenceEqualityComparer.Instance);
            for (int i = first; i <= last; i++)
                range.Add(rows[i]);

            RestoreRowsOutside(range);

            foreach (var row in range)
            {
                _statesBeforeRange.TryAdd(row, row.IsSelected);
                row.IsSelected = _rangeState;
            }
        }

        private void RestoreRowsOutside(HashSet<FileViewModel> range)
        {
            foreach (var (row, stateBefore) in _statesBeforeRange.ToList())
            {
                if (range.Contains(row)) continue;

                row.IsSelected = stateBefore;
                _statesBeforeRange.Remove(row);
            }
        }

        private static int IndexOf(IReadOnlyList<FileViewModel> rows, FileViewModel row)
        {
            for (int i = 0; i < rows.Count; i++)
            {
                if (ReferenceEquals(rows[i], row)) return i;
            }
            return -1;
        }
    }
}
