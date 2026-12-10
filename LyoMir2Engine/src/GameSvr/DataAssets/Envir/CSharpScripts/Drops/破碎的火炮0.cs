using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/破碎的火炮0.txt
    /// Key：Drops/破碎的火炮0
    /// </summary>
    public sealed class Drops_破碎的火炮0_db1f8af8 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/破碎的火炮0");


            registry.Drops.Register(table);
        }
    }
}
