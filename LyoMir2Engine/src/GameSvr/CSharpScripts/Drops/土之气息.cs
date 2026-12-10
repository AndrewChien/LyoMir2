using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/土之气息.txt
    /// Key：Drops/土之气息
    /// </summary>
    public sealed class Drops_土之气息_3ec9c45f : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/土之气息");


            registry.Drops.Register(table);
        }
    }
}
