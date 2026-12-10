using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/雪原祭司.txt
    /// Key：Drops/雪原祭司
    /// </summary>
    public sealed class Drops_雪原祭司_73177534 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/雪原祭司");


            registry.Drops.Register(table);
        }
    }
}
