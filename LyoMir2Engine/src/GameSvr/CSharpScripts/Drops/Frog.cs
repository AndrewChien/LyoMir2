using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/Frog.txt
    /// Key：Drops/Frog
    /// </summary>
    public sealed class Drops_Frog_17685272 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/Frog");


            registry.Drops.Register(table);
        }
    }
}
