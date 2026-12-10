using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/变异宠物兽.txt
    /// Key：Drops/变异宠物兽
    /// </summary>
    public sealed class Drops_变异宠物兽_8493fad1 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/变异宠物兽");


            registry.Drops.Register(table);
        }
    }
}
