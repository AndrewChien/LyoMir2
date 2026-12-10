using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/水龙1.txt
    /// Key：Drops/水龙1
    /// </summary>
    public sealed class Drops_水龙1_e7db31b0 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/水龙1");


            registry.Drops.Register(table);
        }
    }
}
