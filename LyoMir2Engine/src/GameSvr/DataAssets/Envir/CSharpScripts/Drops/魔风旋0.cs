using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/魔风旋0.txt
    /// Key：Drops/魔风旋0
    /// </summary>
    public sealed class Drops_魔风旋0_279b162e : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/魔风旋0");


            registry.Drops.Register(table);
        }
    }
}
