using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/紫月香花.txt
    /// Key：Drops/紫月香花
    /// </summary>
    public sealed class Drops_紫月香花_fb8d3021 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/紫月香花");


            registry.Drops.Register(table);
        }
    }
}
