namespace MirClient.Core.LegacyUi;

[Flags]
public enum MirLegacyShiftState
{
    None = 0,
    Left = 1 << 0,
    Right = 1 << 1,
    Middle = 1 << 2,
    Shift = 1 << 3,
    Ctrl = 1 << 4,
    Alt = 1 << 5,
    Double = 1 << 6
}

public enum MirLegacyMouseButton
{
    Left,
    Right,
    Middle
}

public enum MirLegacyButtonState
{
    Normal,
    Down,
    Move,
    Disabled
}

public enum MirLegacyClickSound
{
    None,
    Stone,
    Glass,
    Normal
}

public enum MirLegacyTextAlignment
{
    Left,
    Center,
    Right
}

public static class MirLegacyKeys
{
    public const int Backspace = 8;
    public const int Tab = 9;
    public const int Enter = 13;
    public const int Escape = 27;
    public const int PageUp = 33;
    public const int PageDown = 34;
    public const int End = 35;
    public const int Home = 36;
    public const int Left = 37;
    public const int Up = 38;
    public const int Right = 39;
    public const int Down = 40;
    public const int Delete = 46;
}

public sealed class MirLegacyClickSoundEventArgs(MirLegacyClickSound sound) : EventArgs
{
    public MirLegacyClickSound Sound { get; } = sound;
}

public sealed class MirLegacyKeyPressEventArgs(char key, MirLegacyShiftState shift = MirLegacyShiftState.None) : EventArgs
{
    public char Key { get; set; } = key;
    public MirLegacyShiftState Shift { get; } = shift;
}

public sealed class MirLegacyKeyDownEventArgs(int key, MirLegacyShiftState shift) : EventArgs
{
    public int Key { get; set; } = key;
    public MirLegacyShiftState Shift { get; } = shift;
}

public class MirLegacyMouseEventArgs(MirLegacyMouseButton button, MirLegacyShiftState shift, int x, int y) : EventArgs
{
    public MirLegacyMouseButton Button { get; } = button;
    public MirLegacyShiftState Shift { get; } = shift;
    public int X { get; } = x;
    public int Y { get; } = y;
}

public sealed class MirLegacyMouseMoveEventArgs(MirLegacyShiftState shift, int x, int y) : EventArgs
{
    public MirLegacyShiftState Shift { get; } = shift;
    public int X { get; } = x;
    public int Y { get; } = y;
}

public sealed class MirLegacyClickEventArgs(int x, int y) : EventArgs
{
    public int X { get; } = x;
    public int Y { get; } = y;
}

public sealed class MirLegacyBackgroundClickEventArgs : EventArgs
{
    public bool WantReturn { get; set; }
}
