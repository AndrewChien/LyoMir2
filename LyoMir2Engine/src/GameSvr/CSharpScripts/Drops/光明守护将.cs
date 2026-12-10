using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/光明守护将.txt
    /// Key：Drops/光明守护将
    /// </summary>
    public sealed class Drops_光明守护将_06d02876 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/光明守护将");


            registry.Drops.Register(table);
        }
    }
}
