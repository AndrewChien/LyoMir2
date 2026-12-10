using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/白象0.txt
    /// Key：Drops/白象0
    /// </summary>
    public sealed class Drops_白象0_47562bef : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/白象0");


            registry.Drops.Register(table);
        }
    }
}
