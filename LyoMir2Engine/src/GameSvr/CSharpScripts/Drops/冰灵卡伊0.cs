using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/冰灵卡伊0.txt
    /// Key：Drops/冰灵卡伊0
    /// </summary>
    public sealed class Drops_冰灵卡伊0_eb1d8451 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/冰灵卡伊0");


            registry.Drops.Register(table);
        }
    }
}
