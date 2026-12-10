using GameSvr.Simulation;

namespace GameSvr;

public partial class TBaseObject
{
    internal bool TryGetEcsFacadeHandle(out TBaseObjectEcsHandle handle) =>
        TBaseObjectEcsFacadeBridge.TryGetHandle(this, out handle);

    internal static bool TryGetEcsFacadeSnapshot(
        TBaseObjectEcsHandle handle,
        out TBaseObjectEcsSnapshot snapshot) =>
        TBaseObjectEcsFacadeBridge.TryGetSnapshot(handle, out snapshot);
}
