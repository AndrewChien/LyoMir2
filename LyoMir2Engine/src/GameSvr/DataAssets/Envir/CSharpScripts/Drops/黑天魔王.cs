using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/黑天魔王.txt
    /// Key：Drops/黑天魔王
    /// </summary>
    public sealed class Drops_黑天魔王_67d515be : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/黑天魔王");


            registry.Drops.Register(table);
        }
    }
}
