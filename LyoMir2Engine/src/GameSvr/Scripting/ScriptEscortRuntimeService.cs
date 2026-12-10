using System;

namespace GameSvr.Scripting
{
    /// <summary>
    /// Current escort runtime state for script compatibility variables.
    /// </summary>
    public sealed class ScriptEscortRuntimeState
    {
        public bool Active { get; set; }
        public string Name { get; set; } = string.Empty;
        public string MapName { get; set; } = string.Empty;
        public int X { get; set; }
        public int Y { get; set; }

        public bool HasActiveEscort => Active
            && !string.IsNullOrWhiteSpace(Name)
            && !string.IsNullOrWhiteSpace(MapName);

        public ScriptEscortRuntimeState Clone()
        {
            return new ScriptEscortRuntimeState
            {
                Active = Active,
                Name = Name,
                MapName = MapName,
                X = X,
                Y = Y
            };
        }

        public void Set(string name, string mapName, int x, int y)
        {
            Name = name ?? string.Empty;
            MapName = mapName ?? string.Empty;
            X = x;
            Y = y;
            Active = true;
            Normalize();
        }

        public void Move(string mapName, int x, int y)
        {
            if (!HasActiveEscort)
            {
                Clear();
                return;
            }

            MapName = mapName ?? string.Empty;
            X = x;
            Y = y;
            Normalize();
        }

        public void Clear()
        {
            Active = false;
            Name = string.Empty;
            MapName = string.Empty;
            X = 0;
            Y = 0;
        }

        public void Normalize()
        {
            Name = (Name ?? string.Empty).Trim();
            MapName = (MapName ?? string.Empty).Trim();
            X = Math.Clamp(X, 0, ushort.MaxValue);
            Y = Math.Clamp(Y, 0, ushort.MaxValue);
            if (!Active || string.IsNullOrEmpty(Name) || string.IsNullOrEmpty(MapName))
            {
                Clear();
            }
        }
    }

    /// <summary>
    /// Exposes current escort create, move, clear and restore entry points for script variables.
    /// Business escort modules should write the player's current escort context through this service.
    /// </summary>
    public static class ScriptEscortRuntimeService
    {
        public static void SetCurrentEscort(TPlayObject player, string name, string mapName, int x, int y)
        {
            if (player == null)
            {
                return;
            }

            player.m_ScriptCommandState ??= new PlayerScriptCommandState();
            player.m_ScriptCommandState.Escort ??= new ScriptEscortRuntimeState();
            player.m_ScriptCommandState.Escort.Set(name, mapName, x, y);
            player.m_ScriptCommandState.Normalize();
        }

        public static void MoveCurrentEscort(TPlayObject player, string mapName, int x, int y)
        {
            if (player == null)
            {
                return;
            }

            player.m_ScriptCommandState ??= new PlayerScriptCommandState();
            player.m_ScriptCommandState.Escort ??= new ScriptEscortRuntimeState();
            player.m_ScriptCommandState.Escort.Move(mapName, x, y);
            player.m_ScriptCommandState.Normalize();
        }

        public static void ClearCurrentEscort(TPlayObject player)
        {
            if (player == null)
            {
                return;
            }

            player.m_ScriptCommandState ??= new PlayerScriptCommandState();
            player.m_ScriptCommandState.Escort ??= new ScriptEscortRuntimeState();
            player.m_ScriptCommandState.Escort.Clear();
            player.m_ScriptCommandState.Normalize();
        }

        public static bool TryGetCurrentEscort(TPlayObject player, out ScriptEscortRuntimeState state)
        {
            state = null;
            if (player?.m_ScriptCommandState == null)
            {
                return false;
            }

            player.m_ScriptCommandState.Normalize();
            var escort = player.m_ScriptCommandState.Escort;
            if (escort == null || !escort.HasActiveEscort)
            {
                return false;
            }

            state = escort;
            return true;
        }
    }
}
