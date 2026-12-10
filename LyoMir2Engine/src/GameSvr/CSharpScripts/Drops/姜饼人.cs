using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/姜饼人.txt
    /// Key：Drops/姜饼人
    /// </summary>
    public sealed class Drops_姜饼人_afecb6c5 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/姜饼人");


            registry.Drops.Register(table);
        }
    }
}
