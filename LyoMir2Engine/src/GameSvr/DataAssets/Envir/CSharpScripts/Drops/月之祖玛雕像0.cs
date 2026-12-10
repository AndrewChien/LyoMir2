using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/月之祖玛雕像0.txt
    /// Key：Drops/月之祖玛雕像0
    /// </summary>
    public sealed class Drops_月之祖玛雕像0_d7422f11 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/月之祖玛雕像0");


            registry.Drops.Register(table);
        }
    }
}
