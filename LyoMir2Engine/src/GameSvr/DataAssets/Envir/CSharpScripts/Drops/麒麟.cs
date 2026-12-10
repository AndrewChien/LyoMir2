using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/麒麟.txt
    /// Key：Drops/麒麟
    /// </summary>
    public sealed class Drops_麒麟_df6c48cf : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/麒麟");


            registry.Drops.Register(table);
        }
    }
}
