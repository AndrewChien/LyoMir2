using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/黑天魔王0.txt
    /// Key：Drops/黑天魔王0
    /// </summary>
    public sealed class Drops_黑天魔王0_72729e82 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/黑天魔王0");


            registry.Drops.Register(table);
        }
    }
}
