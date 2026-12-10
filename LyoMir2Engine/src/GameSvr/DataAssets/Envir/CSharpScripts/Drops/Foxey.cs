using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/Foxey.txt
    /// Key：Drops/Foxey
    /// </summary>
    public sealed class Drops_Foxey_5790e6a2 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/Foxey");


            registry.Drops.Register(table);
        }
    }
}
