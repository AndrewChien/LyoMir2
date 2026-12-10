using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/魔芋精灵.txt
    /// Key：Drops/魔芋精灵
    /// </summary>
    public sealed class Drops_魔芋精灵_0b64f538 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/魔芋精灵");


            registry.Drops.Register(table);
        }
    }
}
