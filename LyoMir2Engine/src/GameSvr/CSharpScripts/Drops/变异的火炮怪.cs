using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/变异的火炮怪.txt
    /// Key：Drops/变异的火炮怪
    /// </summary>
    public sealed class Drops_变异的火炮怪_08667ea3 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/变异的火炮怪");


            registry.Drops.Register(table);
        }
    }
}
