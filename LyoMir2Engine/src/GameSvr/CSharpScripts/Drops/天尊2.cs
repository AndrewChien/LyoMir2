using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/天尊2.txt
    /// Key：Drops/天尊2
    /// </summary>
    public sealed class Drops_天尊2_b38f262a : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/天尊2");


            registry.Drops.Register(table);
        }
    }
}
