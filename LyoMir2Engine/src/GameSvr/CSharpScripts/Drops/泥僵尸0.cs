using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/泥僵尸0.txt
    /// Key：Drops/泥僵尸0
    /// </summary>
    public sealed class Drops_泥僵尸0_837187b8 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/泥僵尸0");


            registry.Drops.Register(table);
        }
    }
}
