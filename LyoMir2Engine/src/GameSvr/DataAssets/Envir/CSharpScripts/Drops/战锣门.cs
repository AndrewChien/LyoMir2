using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/战锣门.txt
    /// Key：Drops/战锣门
    /// </summary>
    public sealed class Drops_战锣门_5ec499a5 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/战锣门");


            registry.Drops.Register(table);
        }
    }
}
