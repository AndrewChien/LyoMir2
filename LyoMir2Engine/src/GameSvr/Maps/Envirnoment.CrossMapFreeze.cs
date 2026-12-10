using GameSvr.Simulation;

namespace GameSvr;

public partial class Envirnoment
{
    private static void AssertCrossMapMutationAllowed(CellType cellType, object value)
    {
        if (cellType != CellType.OS_MOVINGOBJECT
            || value is not TBaseObject actor
            || Volatile.Read(ref actor.m_nCrossMapTransferFrozen) == 0
            || CrossMapMutationAuthorization.IsAuthorized(actor))
        {
            return;
        }

        throw new InvalidOperationException(
            $"对象 {actor.ObjectId} 正在执行跨图事务，拒绝事务外地图写入。");
    }
}
