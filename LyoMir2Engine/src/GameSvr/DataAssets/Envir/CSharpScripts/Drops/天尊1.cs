using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/天尊1.txt
    /// Key：Drops/天尊1
    /// </summary>
    public sealed class Drops_天尊1_571b8639 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/天尊1");


            registry.Drops.Register(table);
        }
    }
}
