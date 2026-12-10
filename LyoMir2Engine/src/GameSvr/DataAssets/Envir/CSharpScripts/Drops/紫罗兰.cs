using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/紫罗兰.txt
    /// Key：Drops/紫罗兰
    /// </summary>
    public sealed class Drops_紫罗兰_b8675f1c : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/紫罗兰");


            registry.Drops.Register(table);
        }
    }
}
