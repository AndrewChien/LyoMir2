using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/紫叶李0.txt
    /// Key：Drops/紫叶李0
    /// </summary>
    public sealed class Drops_紫叶李0_1bacc030 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/紫叶李0");


            registry.Drops.Register(table);
        }
    }
}
