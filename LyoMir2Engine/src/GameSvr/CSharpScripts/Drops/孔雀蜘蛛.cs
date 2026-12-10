using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/孔雀蜘蛛.txt
    /// Key：Drops/孔雀蜘蛛
    /// </summary>
    public sealed class Drops_孔雀蜘蛛_00f88971 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/孔雀蜘蛛");


            registry.Drops.Register(table);
        }
    }
}
