using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/猪八戒.txt
    /// Key：Drops/猪八戒
    /// </summary>
    public sealed class Drops_猪八戒_bbb8ed44 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/猪八戒");


            registry.Drops.Register(table);
        }
    }
}
