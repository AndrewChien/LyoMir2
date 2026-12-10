using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/腐蚀鬼.txt
    /// Key：Drops/腐蚀鬼
    /// </summary>
    public sealed class Drops_腐蚀鬼_14448585 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/腐蚀鬼");


            registry.Drops.Register(table);
        }
    }
}
