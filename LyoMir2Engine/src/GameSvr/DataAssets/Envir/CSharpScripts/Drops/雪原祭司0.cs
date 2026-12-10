using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/雪原祭司0.txt
    /// Key：Drops/雪原祭司0
    /// </summary>
    public sealed class Drops_雪原祭司0_68bbdce9 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/雪原祭司0");


            registry.Drops.Register(table);
        }
    }
}
