using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/无极1.txt
    /// Key：Drops/无极1
    /// </summary>
    public sealed class Drops_无极1_d5e869eb : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/无极1");


            registry.Drops.Register(table);
        }
    }
}
