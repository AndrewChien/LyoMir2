using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/花兔.txt
    /// Key：Drops/花兔
    /// </summary>
    public sealed class Drops_花兔_fcf70022 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/花兔");


            registry.Drops.Register(table);
        }
    }
}
