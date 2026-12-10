using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/Swain1.txt
    /// Key：Drops/Swain1
    /// </summary>
    public sealed class Drops_Swain1_cc8f187e : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/Swain1");


            registry.Drops.Register(table);
        }
    }
}
