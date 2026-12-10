using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/宠物兽.txt
    /// Key：Drops/宠物兽
    /// </summary>
    public sealed class Drops_宠物兽_44adfc64 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/宠物兽");


            registry.Drops.Register(table);
        }
    }
}
