using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/犰狳长老.txt
    /// Key：Drops/犰狳长老
    /// </summary>
    public sealed class Drops_犰狳长老_db8e4936 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/犰狳长老");


            registry.Drops.Register(table);
        }
    }
}
