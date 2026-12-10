using GameSvr.Scripting;
using SystemModule;

namespace GameSvr;

/// <summary>
/// 世界单写线程上的角色存档快照边界。这里只读取角色对象并生成脱离运行态对象图的值快照，
/// 不允许执行 journal、Socket 或数据库 IO。
/// </summary>
internal static class CharacterSaveSnapshotFactory
{
    internal static TSaveRcd Capture(TPlayObject playObject)
    {
        ArgumentNullException.ThrowIfNull(playObject);

        if (playObject is RobotPlayObject robot)
        {
            RobotPlayerIdentityService.ApplyTo(robot);
        }

        var snapshot = new TSaveRcd
        {
            sAccount = playObject.m_sUserID,
            sChrName = playObject.m_sCharName,
            nSessionID = playObject.m_nSessionID,
            PlayObject = playObject,
            HumanRcd = new THumDataInfo(),
            CaptureThreadId = Environment.CurrentManagedThreadId,
            CapturedAtUtc = DateTime.UtcNow
        };
        snapshot.HumanRcd.Data.Initialization();
        playObject.MakeSaveRcd(ref snapshot.HumanRcd);
        snapshot.HumanRcd.Header.sAccount = snapshot.sAccount ?? string.Empty;
        snapshot.HumanRcd.Header.sName = snapshot.sChrName ?? string.Empty;
        snapshot.HumanRcd.Data.sAccount = snapshot.sAccount ?? string.Empty;
        snapshot.HumanRcd.Data.sCharName = snapshot.sChrName ?? string.Empty;

        // MakeSaveRcd 仍会复用部分装备、状态数组等引用；在离开世界线程前做一次纯内存深拷贝，
        // 确保后台 journal/网络序列化永远不会读取仍在变化的角色对象图。
        var payload = ProtoBufDecoder.Serialize(snapshot.HumanRcd);
        snapshot.HumanRcd = payload == null || payload.Length == 0
            ? throw new InvalidOperationException("角色存档快照序列化结果为空。")
            : ProtoBufDecoder.DeSerialize<THumDataInfo>(payload)
                ?? throw new InvalidOperationException("角色存档快照深拷贝失败。");
        return snapshot;
    }
}
