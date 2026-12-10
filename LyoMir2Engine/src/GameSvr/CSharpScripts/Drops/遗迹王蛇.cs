using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/遗迹王蛇.txt
    /// Key：Drops/遗迹王蛇
    /// </summary>
    public sealed class Drops_遗迹王蛇_6175add6 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/遗迹王蛇");


            registry.Drops.Register(table);
        }
    }
}
