using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/蛇16.txt
    /// Key：Drops/蛇16
    /// </summary>
    public sealed class Drops_蛇16_c092cbb5 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/蛇16");


            registry.Drops.Register(table);
        }
    }
}
