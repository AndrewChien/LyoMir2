using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/水龙2.txt
    /// Key：Drops/水龙2
    /// </summary>
    public sealed class Drops_水龙2_7f87be45 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/水龙2");


            registry.Drops.Register(table);
        }
    }
}
