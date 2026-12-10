using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/太古鼠.txt
    /// Key：Drops/太古鼠
    /// </summary>
    public sealed class Drops_太古鼠_c1638990 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/太古鼠");


            registry.Drops.Register(table);
        }
    }
}
