using GameSvr.Scripting;

namespace LomScripts.Root.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/SetBuffs.txt
    /// Key：SetBuffs
    /// </summary>
    public sealed class Root_SetBuffs_d3e71e7f : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            registry.RootConfigs.RegisterSetBuffs(new SetBuffsDefinition(new[]
            {
                "摩鲁的赤色药剂;MaxDC=50;MaxMC=50;MaxSC=50;;",
                "摩鲁的青色药剂;MaxAC=30;MaxMAC=30;幸运=1;;",
                "摩鲁的黄色药剂;生命值数率=30;法力值数率=30;幸运=1;;",
                "暗影侵袭;MaxDC=-50;MaxMC=-50;MaxSC=-50;生命值数率=-30;法力值数率=-30;;",
                "古代宗师祝福;神圣=5;;",
                "黄金宗师祝福;神圣=7;;",
                "华丽雨光;MaxDC=3;MaxMC=3;MaxSC=3;敏捷=3;中毒恢复=1;经验增长数率=30;;",
                "丝绸官服;MaxDC=7;MaxMC=7;MaxSC=7;MaxAC=8;MaxMAC=8;物品掉落数率=30;;",
                "安息之气;经验增长数率=30;;",
                "30%经验值;经验增长数率=30;;",
                "远古气息;经验增长数率=50;;",
                "50%经验值;经验增长数率=50;;",
                "落物纷飞;物品掉落数率=100;;",
                "内尔族的灵药;HP=500;MP=200;;",
                "天灵水;MinDC=3;MaxDC=3;敏捷=3;准确=3;幸运=3;HP=70;;",
                "玉清水;MinDC=1;MaxDC=2;MinMC=1;MaxMC=2;MinSC=1;MaxSC=2;MinAC=2;MaxAC=2;MinMAC=2;MaxMAC=2;幸运=2;;",
                "天人水;MaxMAC=2;幸运=1;HP=130;MP=130;物品掉落数率=30;;",
                "知人水;MaxDC=1;MaxMC=1;MaxSC=1;MaxAC=2;经验增长数率=30;;",
                "龙之特效;MaxDC=0;MaxMC=0;MaxSC=0;MaxAC=0;MaxMAC=0;HP=0;MP=0;;",
                "龙的特效;MaxDC=0;MaxMC=0;MaxSC=0;MaxAC=0;MaxMAC=0;HP=0;MP=0;;",
            }));
        }
    }
}
