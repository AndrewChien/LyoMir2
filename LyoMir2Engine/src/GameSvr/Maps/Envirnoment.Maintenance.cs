namespace GameSvr
{
    internal readonly record struct MapCellMaintenanceResult(
        int ProcessedCells,
        int RemovedMovingEntries,
        int RemovedExpiredItems);

    public partial class Envirnoment
    {
        private int _cellMaintenanceCursor;

        internal MapCellMaintenanceResult ProcessExpiredCellObjects(int maxCells, int nowTick, int itemLifetime)
        {
            if (maxCells <= 0 || MapCellArray == null || MapCellArray.Length == 0)
            {
                return default;
            }

            int processed = Math.Min(maxCells, MapCellArray.Length);
            int removedMoving = 0;
            int removedItems = 0;
            for (int pass = 0; pass < processed; pass++)
            {
                int cellIndex = _cellMaintenanceCursor++;
                if (_cellMaintenanceCursor >= MapCellArray.Length)
                {
                    _cellMaintenanceCursor = 0;
                }

                MapCellinfo cell = MapCellArray[cellIndex];
                if (cell?.ObjList == null || cell.Count == 0)
                {
                    continue;
                }

                int x = cellIndex / wHeight;
                int y = cellIndex % wHeight;
                for (int objectIndex = cell.Count - 1; objectIndex >= 0; objectIndex--)
                {
                    if (objectIndex >= cell.Count)
                    {
                        continue;
                    }

                    CellObject cellObject = cell.ObjList[objectIndex];
                    if (cellObject == null)
                    {
                        cell.Remove(objectIndex);
                        continue;
                    }

                    int age = unchecked(nowTick - cellObject.dwAddTime);
                    if (cellObject.CellType == CellType.OS_MOVINGOBJECT && age >= 60_000)
                    {
                        // Moving entries older than one minute are stale coordinate wrappers left behind by
                        // legacy movement. Removing the wrapper must not delete the actor's current grid handle.
                        cell.Remove(objectIndex);
                        removedMoving++;
                        continue;
                    }

                    if (cellObject.CellType == CellType.OS_ITEMOBJECT && age > itemLifetime)
                    {
                        object value = cellObject.CellObj;
                        if (value != null && DeleteFromMap(x, y, CellType.OS_ITEMOBJECT, value) == 1)
                        {
                            removedItems++;
                        }
                    }
                }

                if (cell.Count == 0)
                {
                    cell.Dispose();
                }
            }

            return new MapCellMaintenanceResult(processed, removedMoving, removedItems);
        }
    }
}
