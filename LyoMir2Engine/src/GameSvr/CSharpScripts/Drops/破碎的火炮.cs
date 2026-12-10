using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/破碎的火炮.txt
    /// Key：Drops/破碎的火炮
    /// </summary>
    public sealed class Drops_破碎的火炮_f454518b : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/破碎的火炮");


            registry.Drops.Register(table);
        }
    }
}
