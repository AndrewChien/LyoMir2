using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/战锣.txt
    /// Key：Drops/战锣
    /// </summary>
    public sealed class Drops_战锣_706d7303 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/战锣");


            registry.Drops.Register(table);
        }
    }
}
