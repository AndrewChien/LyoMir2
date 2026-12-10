using System.Collections.Concurrent;
using System.Globalization;
using SystemModule;

namespace GameSvr.Scripting
{
    public sealed class AreaFlagRequest
    {
        public string Key { get; set; } = string.Empty;
        public string MapName { get; set; } = string.Empty;
        public bool HasArea { get; set; }
        public short X { get; set; }
        public short Y { get; set; }
        public int Width { get; set; } = 1;
        public int Height { get; set; } = 1;
        public bool HasAttribute { get; set; }
        public int Attribute { get; set; }
        public bool RestoreOriginal { get; set; }
        public int Flag { get; set; }
    }

    public sealed class AreaFlagPasteRequest
    {
        public string SourceKey { get; set; } = string.Empty;
        public string DestinationKey { get; set; } = string.Empty;
        public string MapName { get; set; } = string.Empty;
        public short X { get; set; }
        public short Y { get; set; }
        public bool HasAttribute { get; set; }
        public int Attribute { get; set; }
    }

    public sealed class AreaFlagRuntimeService
    {
        private const string DefaultKey = "default";
        private readonly ConcurrentDictionary<string, AreaFlagRegion> _regions = new(StringComparer.OrdinalIgnoreCase);

        public bool TrySetAreaAttr(AreaFlagRequest request, out string message)
        {
            message = string.Empty;
            request ??= new AreaFlagRequest();
            var key = NormalizeKey(request.Key);
            if (request.RestoreOriginal)
            {
                return TryRestoreOriginal(key, out message);
            }

            if (!request.HasAttribute || !TryNormalizeAttribute(request.Attribute, out var attribute))
            {
                message = "invalid area attribute";
                return false;
            }

            if (!TryResolveArea(request, out var envir, out var left, out var top, out var width, out var height, out message))
            {
                return false;
            }

            var cells = new List<AreaFlagCell>();
            var applied = ApplyRectangle(envir, left, top, width, height, attribute, cells);
            if (applied <= 0)
            {
                message = "area has no valid cell";
                return false;
            }

            _regions[key] = new AreaFlagRegion
            {
                Key = key,
                MapName = envir.sMapName,
                X = left,
                Y = top,
                Width = width,
                Height = height,
                Flag = request.Flag,
                Cells = cells,
                LastUpdatedTick = HUtil32.GetTickCount()
            };
            return true;
        }

        public bool TryTestFlag(AreaFlagRequest request, out string message)
        {
            message = string.Empty;
            request ??= new AreaFlagRequest();
            var key = NormalizeKey(request.Key);
            if (request.HasArea)
            {
                if (!TryResolveArea(request, out var envir, out var left, out var top, out var width, out var height, out message))
                {
                    return false;
                }

                if (request.HasAttribute)
                {
                    if (!TryNormalizeAttribute(request.Attribute, out var attribute))
                    {
                        message = "invalid area attribute";
                        return false;
                    }

                    return TestRectangle(envir, left, top, width, height, attribute, out message);
                }

                var cells = CaptureRectangle(envir, left, top, width, height);
                if (cells.Count == 0)
                {
                    message = "area has no valid cell";
                    return false;
                }

                _regions[key] = new AreaFlagRegion
                {
                    Key = key,
                    MapName = envir.sMapName,
                    X = left,
                    Y = top,
                    Width = width,
                    Height = height,
                    Flag = request.Flag,
                    Cells = cells,
                    LastUpdatedTick = HUtil32.GetTickCount()
                };
                return true;
            }

            if (!_regions.TryGetValue(key, out var region))
            {
                message = "area flag not found";
                return false;
            }

            return TestRegion(region, out message);
        }

        public bool TryApplyFlag(string key, bool hasAttribute, int attributeValue, bool restoreOriginal, out string message)
        {
            message = string.Empty;
            key = NormalizeKey(key);
            if (restoreOriginal)
            {
                return TryRestoreOriginal(key, out message);
            }

            if (!_regions.TryGetValue(key, out var region))
            {
                message = "area flag not found";
                return false;
            }

            CellAttribute? attribute = null;
            if (hasAttribute)
            {
                if (!TryNormalizeAttribute(attributeValue, out var parsed))
                {
                    message = "invalid area attribute";
                    return false;
                }

                attribute = parsed;
            }

            var applied = ApplyRegion(region, attribute);
            if (applied <= 0)
            {
                message = "area has no valid cell";
                return false;
            }

            region.LastUpdatedTick = HUtil32.GetTickCount();
            return true;
        }

        public bool TryPasteFlag(AreaFlagPasteRequest request, out string message)
        {
            message = string.Empty;
            request ??= new AreaFlagPasteRequest();
            var sourceKey = NormalizeKey(request.SourceKey);
            if (!_regions.TryGetValue(sourceKey, out var source))
            {
                message = "area flag not found";
                return false;
            }

            var mapName = string.IsNullOrWhiteSpace(request.MapName) ? source.MapName : request.MapName.Trim();
            var envir = M2Share.MapManager?.FindMap(mapName);
            if (envir == null)
            {
                message = "map not found";
                return false;
            }

            CellAttribute? overrideAttribute = null;
            if (request.HasAttribute)
            {
                if (!TryNormalizeAttribute(request.Attribute, out var parsed))
                {
                    message = "invalid area attribute";
                    return false;
                }

                overrideAttribute = parsed;
            }

            var destKey = string.IsNullOrWhiteSpace(request.DestinationKey)
                ? BuildAreaKey(envir.sMapName, request.X, request.Y, source.Width, source.Height)
                : NormalizeKey(request.DestinationKey);
            var pastedCells = new List<AreaFlagCell>();
            foreach (var sourceCell in source.Cells)
            {
                var x = request.X + sourceCell.OffsetX;
                var y = request.Y + sourceCell.OffsetY;
                if (!TryGetCell(envir, x, y, out var cell))
                {
                    continue;
                }

                var targetAttribute = overrideAttribute ?? sourceCell.Attribute;
                pastedCells.Add(new AreaFlagCell
                {
                    OffsetX = sourceCell.OffsetX,
                    OffsetY = sourceCell.OffsetY,
                    OriginalAttribute = cell.Attribute,
                    Attribute = targetAttribute
                });
                cell.Attribute = targetAttribute;
            }

            if (pastedCells.Count == 0)
            {
                message = "area has no valid cell";
                return false;
            }

            _regions[destKey] = new AreaFlagRegion
            {
                Key = destKey,
                MapName = envir.sMapName,
                X = request.X,
                Y = request.Y,
                Width = source.Width,
                Height = source.Height,
                Flag = source.Flag,
                Cells = pastedCells,
                LastUpdatedTick = HUtil32.GetTickCount()
            };
            return true;
        }

        public static string NormalizeKey(string key)
        {
            return string.IsNullOrWhiteSpace(key) ? DefaultKey : key.Trim();
        }

        private bool TryRestoreOriginal(string key, out string message)
        {
            message = string.Empty;
            key = NormalizeKey(key);
            if (!_regions.TryRemove(key, out var region))
            {
                message = "area flag not found";
                return false;
            }

            var restored = ApplyRegion(region, null, restoreOriginal: true);
            if (restored <= 0)
            {
                message = "area has no valid cell";
                return false;
            }

            return true;
        }

        private static bool TryResolveArea(
            AreaFlagRequest request,
            out Envirnoment envir,
            out short left,
            out short top,
            out int width,
            out int height,
            out string message)
        {
            envir = null;
            left = 0;
            top = 0;
            width = 0;
            height = 0;
            message = string.Empty;

            if (!request.HasArea)
            {
                message = "area not specified";
                return false;
            }

            var mapName = request.MapName?.Trim();
            if (string.IsNullOrWhiteSpace(mapName))
            {
                message = "map not found";
                return false;
            }

            envir = M2Share.MapManager?.FindMap(mapName);
            if (envir == null)
            {
                message = "map not found";
                return false;
            }

            if (request.Width <= 0 || request.Height <= 0)
            {
                message = "invalid area size";
                return false;
            }

            var minX = Math.Max(0, (int)request.X);
            var minY = Math.Max(0, (int)request.Y);
            var maxX = Math.Min(envir.wWidth - 1, request.X + request.Width - 1);
            var maxY = Math.Min(envir.wHeight - 1, request.Y + request.Height - 1);
            if (maxX < minX || maxY < minY)
            {
                message = "area out of map";
                return false;
            }

            left = (short)minX;
            top = (short)minY;
            width = maxX - minX + 1;
            height = maxY - minY + 1;
            return true;
        }

        private static int ApplyRectangle(
            Envirnoment envir,
            short left,
            short top,
            int width,
            int height,
            CellAttribute attribute,
            List<AreaFlagCell> cells)
        {
            var applied = 0;
            for (var x = left; x < left + width; x++)
            {
                for (var y = top; y < top + height; y++)
                {
                    if (!TryGetCell(envir, x, y, out var cell))
                    {
                        continue;
                    }

                    cells.Add(new AreaFlagCell
                    {
                        OffsetX = (short)(x - left),
                        OffsetY = (short)(y - top),
                        OriginalAttribute = cell.Attribute,
                        Attribute = attribute
                    });
                    cell.Attribute = attribute;
                    applied++;
                }
            }

            return applied;
        }

        private static List<AreaFlagCell> CaptureRectangle(Envirnoment envir, short left, short top, int width, int height)
        {
            var cells = new List<AreaFlagCell>();
            for (var x = left; x < left + width; x++)
            {
                for (var y = top; y < top + height; y++)
                {
                    if (!TryGetCell(envir, x, y, out var cell))
                    {
                        continue;
                    }

                    cells.Add(new AreaFlagCell
                    {
                        OffsetX = (short)(x - left),
                        OffsetY = (short)(y - top),
                        OriginalAttribute = cell.Attribute,
                        Attribute = cell.Attribute
                    });
                }
            }

            return cells;
        }

        private static bool TestRectangle(Envirnoment envir, short left, short top, int width, int height, CellAttribute attribute, out string message)
        {
            message = string.Empty;
            var tested = 0;
            for (var x = left; x < left + width; x++)
            {
                for (var y = top; y < top + height; y++)
                {
                    if (!TryGetCell(envir, x, y, out var cell))
                    {
                        continue;
                    }

                    tested++;
                    if (cell.Attribute != attribute)
                    {
                        message = "area flag mismatch";
                        return false;
                    }
                }
            }

            if (tested <= 0)
            {
                message = "area has no valid cell";
                return false;
            }

            return true;
        }

        private static bool TestRegion(AreaFlagRegion region, out string message)
        {
            message = string.Empty;
            var envir = M2Share.MapManager?.FindMap(region.MapName);
            if (envir == null)
            {
                message = "map not found";
                return false;
            }

            foreach (var regionCell in region.Cells)
            {
                if (!TryGetCell(envir, region.X + regionCell.OffsetX, region.Y + regionCell.OffsetY, out var cell)
                    || cell.Attribute != regionCell.Attribute)
                {
                    message = "area flag mismatch";
                    return false;
                }
            }

            return region.Cells.Count > 0;
        }

        private static int ApplyRegion(AreaFlagRegion region, CellAttribute? overrideAttribute, bool restoreOriginal = false)
        {
            var envir = M2Share.MapManager?.FindMap(region.MapName);
            if (envir == null)
            {
                return 0;
            }

            var applied = 0;
            foreach (var regionCell in region.Cells)
            {
                if (!TryGetCell(envir, region.X + regionCell.OffsetX, region.Y + regionCell.OffsetY, out var cell))
                {
                    continue;
                }

                var attribute = restoreOriginal
                    ? regionCell.OriginalAttribute
                    : overrideAttribute ?? regionCell.Attribute;
                cell.Attribute = attribute;
                if (!restoreOriginal && overrideAttribute.HasValue)
                {
                    regionCell.Attribute = attribute;
                }

                applied++;
            }

            return applied;
        }

        private static bool TryGetCell(Envirnoment envir, int x, int y, out MapCellinfo cell)
        {
            cell = null;
            if (envir == null)
            {
                return false;
            }

            var success = false;
            cell = envir.GetMapCellInfo(x, y, ref success);
            return success && cell != null;
        }

        private static bool TryNormalizeAttribute(int value, out CellAttribute attribute)
        {
            switch (value)
            {
                case 0:
                    attribute = CellAttribute.Walk;
                    return true;
                case 1:
                    attribute = CellAttribute.HighWall;
                    return true;
                case 2:
                    attribute = CellAttribute.LowWall;
                    return true;
                default:
                    attribute = CellAttribute.Walk;
                    return false;
            }
        }

        private static string BuildAreaKey(string mapName, int x, int y, int width, int height)
        {
            return string.Join(
                "|",
                (mapName ?? string.Empty).Trim().ToUpperInvariant(),
                x.ToString(CultureInfo.InvariantCulture),
                y.ToString(CultureInfo.InvariantCulture),
                width.ToString(CultureInfo.InvariantCulture),
                height.ToString(CultureInfo.InvariantCulture));
        }
    }

    internal sealed class AreaFlagRegion
    {
        public string Key { get; set; } = string.Empty;
        public string MapName { get; set; } = string.Empty;
        public short X { get; set; }
        public short Y { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }
        public int Flag { get; set; }
        public List<AreaFlagCell> Cells { get; set; } = new();
        public int LastUpdatedTick { get; set; }
    }

    internal sealed class AreaFlagCell
    {
        public short OffsetX { get; set; }
        public short OffsetY { get; set; }
        public CellAttribute OriginalAttribute { get; set; }
        public CellAttribute Attribute { get; set; }
    }
}
