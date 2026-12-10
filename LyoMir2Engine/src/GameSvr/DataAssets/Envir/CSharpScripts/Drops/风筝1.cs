using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/风筝1.txt
    /// Key：Drops/风筝1
    /// </summary>
    public sealed class Drops_风筝1_38e5f77b : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/风筝1");


            registry.Drops.Register(table);
        }
    }
}
