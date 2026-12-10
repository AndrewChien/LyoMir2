using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/木之气息.txt
    /// Key：Drops/木之气息
    /// </summary>
    public sealed class Drops_木之气息_0ccf12fe : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/木之气息");


            registry.Drops.Register(table);
        }
    }
}
