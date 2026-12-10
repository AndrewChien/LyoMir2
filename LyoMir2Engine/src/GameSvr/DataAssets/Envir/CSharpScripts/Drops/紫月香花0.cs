using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/紫月香花0.txt
    /// Key：Drops/紫月香花0
    /// </summary>
    public sealed class Drops_紫月香花0_78d2795b : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/紫月香花0");


            registry.Drops.Register(table);
        }
    }
}
