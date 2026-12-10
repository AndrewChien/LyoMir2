using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/太古兽0.txt
    /// Key：Drops/太古兽0
    /// </summary>
    public sealed class Drops_太古兽0_3ce5b51c : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/太古兽0");


            registry.Drops.Register(table);
        }
    }
}
