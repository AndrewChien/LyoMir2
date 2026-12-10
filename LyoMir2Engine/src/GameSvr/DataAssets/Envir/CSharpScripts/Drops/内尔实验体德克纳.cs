using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/内尔实验体德克纳.txt
    /// Key：Drops/内尔实验体德克纳
    /// </summary>
    public sealed class Drops_内尔实验体德克纳_ef813709 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/内尔实验体德克纳");


            registry.Drops.Register(table);
        }
    }
}
