using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/古代月之祖玛卫士.txt
    /// Key：Drops/古代月之祖玛卫士
    /// </summary>
    public sealed class Drops_古代月之祖玛卫士_a6b7fae7 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/古代月之祖玛卫士");


            registry.Drops.Register(table);
        }
    }
}
