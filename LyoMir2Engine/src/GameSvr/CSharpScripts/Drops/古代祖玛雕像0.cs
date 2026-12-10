using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/古代祖玛雕像0.txt
    /// Key：Drops/古代祖玛雕像0
    /// </summary>
    public sealed class Drops_古代祖玛雕像0_3d7fd8c8 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/古代祖玛雕像0");


            registry.Drops.Register(table);
        }
    }
}
