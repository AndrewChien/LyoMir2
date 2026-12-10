using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/Clone.txt
    /// Key：Drops/Clone
    /// </summary>
    public sealed class Drops_Clone_7f02b030 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/Clone");


            registry.Drops.Register(table);
        }
    }
}
