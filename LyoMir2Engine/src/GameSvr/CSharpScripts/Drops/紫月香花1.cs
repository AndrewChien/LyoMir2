using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/紫月香花1.txt
    /// Key：Drops/紫月香花1
    /// </summary>
    public sealed class Drops_紫月香花1_af1063e8 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/紫月香花1");


            registry.Drops.Register(table);
        }
    }
}
