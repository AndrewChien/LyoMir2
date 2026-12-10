using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/冰兽.txt
    /// Key：Drops/冰兽
    /// </summary>
    public sealed class Drops_冰兽_390ddd1b : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/冰兽");


            registry.Drops.Register(table);
        }
    }
}
