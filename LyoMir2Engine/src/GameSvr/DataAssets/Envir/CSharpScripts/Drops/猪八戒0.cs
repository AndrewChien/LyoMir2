using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/猪八戒0.txt
    /// Key：Drops/猪八戒0
    /// </summary>
    public sealed class Drops_猪八戒0_3993d6c5 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/猪八戒0");


            registry.Drops.Register(table);
        }
    }
}
