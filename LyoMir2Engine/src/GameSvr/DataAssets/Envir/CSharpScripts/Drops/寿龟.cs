using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/寿龟.txt
    /// Key：Drops/寿龟
    /// </summary>
    public sealed class Drops_寿龟_7b85825d : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/寿龟");


            registry.Drops.Register(table);
        }
    }
}
