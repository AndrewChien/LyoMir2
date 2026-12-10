using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/治愈.txt
    /// Key：Drops/治愈
    /// </summary>
    public sealed class Drops_治愈_e939e9fa : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/治愈");


            registry.Drops.Register(table);
        }
    }
}
