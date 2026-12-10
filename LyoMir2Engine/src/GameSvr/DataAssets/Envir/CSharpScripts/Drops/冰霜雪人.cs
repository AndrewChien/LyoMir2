using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/冰霜雪人.txt
    /// Key：Drops/冰霜雪人
    /// </summary>
    public sealed class Drops_冰霜雪人_ac3cf997 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/冰霜雪人");


            registry.Drops.Register(table);
        }
    }
}
