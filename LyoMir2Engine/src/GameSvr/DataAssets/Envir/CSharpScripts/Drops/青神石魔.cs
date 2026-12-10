using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/青神石魔.txt
    /// Key：Drops/青神石魔
    /// </summary>
    public sealed class Drops_青神石魔_7f2933c6 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/青神石魔");


            registry.Drops.Register(table);
        }
    }
}
