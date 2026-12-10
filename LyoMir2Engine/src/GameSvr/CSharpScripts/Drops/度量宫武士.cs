using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/度量宫武士.txt
    /// Key：Drops/度量宫武士
    /// </summary>
    public sealed class Drops_度量宫武士_f329b4d5 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/度量宫武士");


            registry.Drops.Register(table);
        }
    }
}
