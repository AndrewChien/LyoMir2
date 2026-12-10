using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/魔风石怪.txt
    /// Key：Drops/魔风石怪
    /// </summary>
    public sealed class Drops_魔风石怪_3b65da3e : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/魔风石怪");


            registry.Drops.Register(table);
        }
    }
}
