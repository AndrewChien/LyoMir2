using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/地宫修道者.txt
    /// Key：Drops/地宫修道者
    /// </summary>
    public sealed class Drops_地宫修道者_8a4cd700 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/地宫修道者");


            registry.Drops.Register(table);
        }
    }
}
