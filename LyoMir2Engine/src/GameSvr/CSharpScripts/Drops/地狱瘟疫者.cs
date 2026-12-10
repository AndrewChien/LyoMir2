using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/地狱瘟疫者.txt
    /// Key：Drops/地狱瘟疫者
    /// </summary>
    public sealed class Drops_地狱瘟疫者_b361d497 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/地狱瘟疫者");


            registry.Drops.Register(table);
        }
    }
}
