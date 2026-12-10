using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/木盒.txt
    /// Key：Drops/木盒
    /// </summary>
    public sealed class Drops_木盒_3f568aaa : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/木盒");


            registry.Drops.Register(table);
        }
    }
}
