using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/冰灵卡伊.txt
    /// Key：Drops/冰灵卡伊
    /// </summary>
    public sealed class Drops_冰灵卡伊_e30f98b2 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/冰灵卡伊");


            registry.Drops.Register(table);
        }
    }
}
