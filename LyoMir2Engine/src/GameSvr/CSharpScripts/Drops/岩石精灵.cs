using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/岩石精灵.txt
    /// Key：Drops/岩石精灵
    /// </summary>
    public sealed class Drops_岩石精灵_80980039 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/岩石精灵");


            registry.Drops.Register(table);
        }
    }
}
