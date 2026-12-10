using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/古代腐蚀鬼.txt
    /// Key：Drops/古代腐蚀鬼
    /// </summary>
    public sealed class Drops_古代腐蚀鬼_40907b99 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/古代腐蚀鬼");


            registry.Drops.Register(table);
        }
    }
}
