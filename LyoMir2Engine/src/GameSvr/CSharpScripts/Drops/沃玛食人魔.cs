using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/沃玛食人魔.txt
    /// Key：Drops/沃玛食人魔
    /// </summary>
    public sealed class Drops_沃玛食人魔_10cf04bf : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/沃玛食人魔");


            registry.Drops.Register(table);
        }
    }
}
