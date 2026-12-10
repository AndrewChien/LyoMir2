using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/巨型蘑菇0.txt
    /// Key：Drops/巨型蘑菇0
    /// </summary>
    public sealed class Drops_巨型蘑菇0_26ed9429 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/巨型蘑菇0");


            registry.Drops.Register(table);
        }
    }
}
