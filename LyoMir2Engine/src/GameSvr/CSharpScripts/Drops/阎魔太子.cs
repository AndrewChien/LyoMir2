using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/阎魔太子.txt
    /// Key：Drops/阎魔太子
    /// </summary>
    public sealed class Drops_阎魔太子_7bac5204 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/阎魔太子");


            registry.Drops.Register(table);
        }
    }
}
