using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/古代月之祖玛雕像.txt
    /// Key：Drops/古代月之祖玛雕像
    /// </summary>
    public sealed class Drops_古代月之祖玛雕像_fa4cdd58 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/古代月之祖玛雕像");


            registry.Drops.Register(table);
        }
    }
}
