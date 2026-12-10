using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/冰僵尸0.txt
    /// Key：Drops/冰僵尸0
    /// </summary>
    public sealed class Drops_冰僵尸0_1ad3e9e8 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/冰僵尸0");


            registry.Drops.Register(table);
        }
    }
}
