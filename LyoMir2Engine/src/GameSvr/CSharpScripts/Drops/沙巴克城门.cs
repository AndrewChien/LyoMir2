using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/沙巴克城门.txt
    /// Key：Drops/沙巴克城门
    /// </summary>
    public sealed class Drops_沙巴克城门_cbd5fd3d : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/沙巴克城门");


            registry.Drops.Register(table);
        }
    }
}
