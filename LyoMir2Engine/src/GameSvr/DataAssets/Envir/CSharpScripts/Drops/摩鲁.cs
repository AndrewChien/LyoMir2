using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/摩鲁.txt
    /// Key：Drops/摩鲁
    /// </summary>
    public sealed class Drops_摩鲁_bd5994e1 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/摩鲁");


            registry.Drops.Register(table);
        }
    }
}
