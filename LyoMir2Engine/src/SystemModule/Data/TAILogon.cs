namespace SystemModule;

/// <summary>
/// 假人登陆结构
/// </summary>
public class TAILogon
{
    public string sCharName;//名字
    public string sMapName;//地图
    public string sConfigFileName;//人物配置路径
    public string sHeroConfigFileName;//英雄配置路径
    public string sFilePath;
    public string sConfigListFileName;//人物配置列表目录
    public string sHeroConfigListFileName;//英雄配置列表目录
    public short nX;//X坐标
    public short nY;//Y坐标
    public bool boHasRuntimeState;//是否携带运行态恢复数据
    public string sHomeMap;//回城地图
    public short nHomeX;//回城X坐标
    public short nHomeY;//回城Y坐标
    public bool boProtectStatus;//守护模式
    public string sManagedMapName;//挂机地图
    public short nProtectTargetX;//守护X坐标
    public short nProtectTargetY;//守护Y坐标
    public bool boProtectOK;//是否已到达守护坐标
    public int nGotoProtectXYCount;//走向守护坐标计数
    public int nAutoReviveCount;//死亡自动复活次数
}
