using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/兔子.txt
    /// Key：Drops/兔子
    /// </summary>
    public sealed class Drops_兔子_9cb16854 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/兔子");


            registry.Drops.Register(table);
        }
    }
}
