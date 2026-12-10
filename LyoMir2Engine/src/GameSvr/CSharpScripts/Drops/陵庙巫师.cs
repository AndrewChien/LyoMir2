using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/陵庙巫师.txt
    /// Key：Drops/陵庙巫师
    /// </summary>
    public sealed class Drops_陵庙巫师_e92e09a6 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/陵庙巫师");


            registry.Drops.Register(table);
        }
    }
}
