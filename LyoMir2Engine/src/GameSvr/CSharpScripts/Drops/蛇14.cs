using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/蛇14.txt
    /// Key：Drops/蛇14
    /// </summary>
    public sealed class Drops_蛇14_bbd70fea : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/蛇14");


            registry.Drops.Register(table);
        }
    }
}
