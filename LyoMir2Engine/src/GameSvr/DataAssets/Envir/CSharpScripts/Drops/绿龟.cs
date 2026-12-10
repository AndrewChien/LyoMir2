using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/绿龟.txt
    /// Key：Drops/绿龟
    /// </summary>
    public sealed class Drops_绿龟_1ebaed2e : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/绿龟");


            registry.Drops.Register(table);
        }
    }
}
