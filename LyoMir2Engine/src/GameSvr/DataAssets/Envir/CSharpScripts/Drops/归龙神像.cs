using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/归龙神像.txt
    /// Key：Drops/归龙神像
    /// </summary>
    public sealed class Drops_归龙神像_43d4f745 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/归龙神像");


            registry.Drops.Register(table);
        }
    }
}
