using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/燃烧昆仑城门.txt
    /// Key：Drops/燃烧昆仑城门
    /// </summary>
    public sealed class Drops_燃烧昆仑城门_e8a66697 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/燃烧昆仑城门");


            registry.Drops.Register(table);
        }
    }
}
