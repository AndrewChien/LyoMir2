using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/狮北城南墙壁.txt
    /// Key：Drops/狮北城南墙壁
    /// </summary>
    public sealed class Drops_狮北城南墙壁_51e5aeae : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/狮北城南墙壁");


            registry.Drops.Register(table);
        }
    }
}
