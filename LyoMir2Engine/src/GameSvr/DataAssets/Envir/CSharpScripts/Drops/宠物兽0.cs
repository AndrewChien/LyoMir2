using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/宠物兽0.txt
    /// Key：Drops/宠物兽0
    /// </summary>
    public sealed class Drops_宠物兽0_a7201ec9 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/宠物兽0");


            registry.Drops.Register(table);
        }
    }
}
