using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/闪电.txt
    /// Key：Drops/闪电
    /// </summary>
    public sealed class Drops_闪电_e45213a7 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/闪电");


            registry.Drops.Register(table);
        }
    }
}
