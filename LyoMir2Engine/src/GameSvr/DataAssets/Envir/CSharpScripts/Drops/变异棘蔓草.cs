using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/变异棘蔓草.txt
    /// Key：Drops/变异棘蔓草
    /// </summary>
    public sealed class Drops_变异棘蔓草_af8d369f : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/变异棘蔓草");


            registry.Drops.Register(table);
        }
    }
}
