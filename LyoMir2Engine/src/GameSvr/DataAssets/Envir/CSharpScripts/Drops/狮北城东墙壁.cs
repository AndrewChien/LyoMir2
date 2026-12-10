using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/狮北城东墙壁.txt
    /// Key：Drops/狮北城东墙壁
    /// </summary>
    public sealed class Drops_狮北城东墙壁_c7ed953c : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/狮北城东墙壁");


            registry.Drops.Register(table);
        }
    }
}
