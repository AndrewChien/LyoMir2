using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/圣诞树.txt
    /// Key：Drops/圣诞树
    /// </summary>
    public sealed class Drops_圣诞树_ea8ab0d9 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/圣诞树");


            registry.Drops.Register(table);
        }
    }
}
