using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/魔风旋.txt
    /// Key：Drops/魔风旋
    /// </summary>
    public sealed class Drops_魔风旋_c25b85d8 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/魔风旋");


            registry.Drops.Register(table);
        }
    }
}
