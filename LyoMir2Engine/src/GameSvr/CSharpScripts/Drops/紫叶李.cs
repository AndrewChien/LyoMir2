using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/紫叶李.txt
    /// Key：Drops/紫叶李
    /// </summary>
    public sealed class Drops_紫叶李_07600b96 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/紫叶李");


            registry.Drops.Register(table);
        }
    }
}
