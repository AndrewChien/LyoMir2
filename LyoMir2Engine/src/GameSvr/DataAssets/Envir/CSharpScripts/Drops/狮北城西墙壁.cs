using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/狮北城西墙壁.txt
    /// Key：Drops/狮北城西墙壁
    /// </summary>
    public sealed class Drops_狮北城西墙壁_c0742f12 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/狮北城西墙壁");


            registry.Drops.Register(table);
        }
    }
}
