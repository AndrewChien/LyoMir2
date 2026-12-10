namespace GameSvr
{
    public partial class MapManager
    {
        internal MapCellMaintenanceResult ProcessExpiredCellObjects(int maxCells, int nowTick, int itemLifetime)
        {
            if (maxCells <= 0 || _maintenanceMaps.Count == 0)
            {
                return default;
            }

            int remaining = maxCells;
            int processed = 0;
            int removedMoving = 0;
            int removedItems = 0;
            int consecutiveNoProgress = 0;
            while (remaining > 0 && consecutiveNoProgress < _maintenanceMaps.Count)
            {
                if (_maintenanceMapCursor >= _maintenanceMaps.Count)
                {
                    _maintenanceMapCursor = 0;
                }

                Envirnoment environment = _maintenanceMaps[_maintenanceMapCursor++];
                int budget = Math.Min(remaining, 64);
                MapCellMaintenanceResult result = environment.ProcessExpiredCellObjects(budget, nowTick, itemLifetime);
                if (result.ProcessedCells == 0)
                {
                    consecutiveNoProgress++;
                    continue;
                }

                consecutiveNoProgress = 0;
                remaining -= result.ProcessedCells;
                processed += result.ProcessedCells;
                removedMoving += result.RemovedMovingEntries;
                removedItems += result.RemovedExpiredItems;
            }

            return new MapCellMaintenanceResult(processed, removedMoving, removedItems);
        }
    }
}
