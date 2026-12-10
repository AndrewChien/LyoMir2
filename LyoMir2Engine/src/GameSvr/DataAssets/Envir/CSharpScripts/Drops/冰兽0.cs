using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/冰兽0.txt
    /// Key：Drops/冰兽0
    /// </summary>
    public sealed class Drops_冰兽0_b02cd038 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/冰兽0");


            registry.Drops.Register(table);
        }
    }
}
