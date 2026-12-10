using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/古代黑色恶蛆.txt
    /// Key：Drops/古代黑色恶蛆
    /// </summary>
    public sealed class Drops_古代黑色恶蛆_5144a76c : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/古代黑色恶蛆");


            registry.Drops.Register(table);
        }
    }
}
