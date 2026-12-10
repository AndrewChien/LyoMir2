using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/异秘鱼人.txt
    /// Key：Drops/异秘鱼人
    /// </summary>
    public sealed class Drops_异秘鱼人_9c975cf8 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/异秘鱼人");


            registry.Drops.Register(table);
        }
    }
}
