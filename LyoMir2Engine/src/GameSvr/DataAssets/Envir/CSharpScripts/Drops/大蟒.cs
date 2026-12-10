using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/大蟒.txt
    /// Key：Drops/大蟒
    /// </summary>
    public sealed class Drops_大蟒_76cf207d : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/大蟒");


            registry.Drops.Register(table);
        }
    }
}
