using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/封印罐.txt
    /// Key：Drops/封印罐
    /// </summary>
    public sealed class Drops_封印罐_a52d5439 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/封印罐");


            registry.Drops.Register(table);
        }
    }
}
