using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/ChariotBallista.txt
    /// Key：Drops/ChariotBallista
    /// </summary>
    public sealed class Drops_ChariotBallista_abc19633 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/ChariotBallista");


            registry.Drops.Register(table);
        }
    }
}
