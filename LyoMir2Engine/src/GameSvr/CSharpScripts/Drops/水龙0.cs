using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/水龙0.txt
    /// Key：Drops/水龙0
    /// </summary>
    public sealed class Drops_水龙0_f7d52811 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/水龙0");


            registry.Drops.Register(table);
        }
    }
}
