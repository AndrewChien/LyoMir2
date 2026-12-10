using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/古代白野猪.txt
    /// Key：Drops/古代白野猪
    /// </summary>
    public sealed class Drops_古代白野猪_b65f3744 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/古代白野猪");


            registry.Drops.Register(table);
        }
    }
}
