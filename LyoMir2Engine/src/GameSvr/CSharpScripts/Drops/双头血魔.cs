using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/双头血魔.txt
    /// Key：Drops/双头血魔
    /// </summary>
    public sealed class Drops_双头血魔_8969b785 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/双头血魔");


            registry.Drops.Register(table);
        }
    }
}
