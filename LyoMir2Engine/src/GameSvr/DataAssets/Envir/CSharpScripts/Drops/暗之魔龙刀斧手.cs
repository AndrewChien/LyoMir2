using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/暗之魔龙刀斧手.txt
    /// Key：Drops/暗之魔龙刀斧手
    /// </summary>
    public sealed class Drops_暗之魔龙刀斧手_d93e50be : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/暗之魔龙刀斧手");


            registry.Drops.Register(table);
        }
    }
}
