using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/半兽战士20.txt
    /// Key：Drops/半兽战士20
    /// </summary>
    public sealed class Drops_半兽战士20_8f613edf : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/半兽战士20");


            registry.Drops.Register(table);
        }
    }
}
