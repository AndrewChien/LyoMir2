using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/草丛龟.txt
    /// Key：Drops/草丛龟
    /// </summary>
    public sealed class Drops_草丛龟_5885791d : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/草丛龟");


            registry.Drops.Register(table);
        }
    }
}
