using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/紫月香花10.txt
    /// Key：Drops/紫月香花10
    /// </summary>
    public sealed class Drops_紫月香花10_84d71a9d : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/紫月香花10");


            registry.Drops.Register(table);
        }
    }
}
