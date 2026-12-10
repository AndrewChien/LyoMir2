using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/月之祖玛卫士.txt
    /// Key：Drops/月之祖玛卫士
    /// </summary>
    public sealed class Drops_月之祖玛卫士_5de0b5e7 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/月之祖玛卫士");


            registry.Drops.Register(table);
        }
    }
}
