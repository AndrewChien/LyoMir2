using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/水龙20.txt
    /// Key：Drops/水龙20
    /// </summary>
    public sealed class Drops_水龙20_643d41c9 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/水龙20");


            registry.Drops.Register(table);
        }
    }
}
