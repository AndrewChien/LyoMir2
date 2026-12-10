using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/犰狳.txt
    /// Key：Drops/犰狳
    /// </summary>
    public sealed class Drops_犰狳_8abea71f : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/犰狳");


            registry.Drops.Register(table);
        }
    }
}
