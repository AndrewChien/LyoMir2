using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/双头血魔0.txt
    /// Key：Drops/双头血魔0
    /// </summary>
    public sealed class Drops_双头血魔0_f91b5660 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/双头血魔0");


            registry.Drops.Register(table);
        }
    }
}
