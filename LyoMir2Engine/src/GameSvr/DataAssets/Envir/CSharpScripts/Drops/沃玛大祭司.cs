using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/沃玛大祭司.txt
    /// Key：Drops/沃玛大祭司
    /// </summary>
    public sealed class Drops_沃玛大祭司_74f07711 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/沃玛大祭司");


            registry.Drops.Register(table);
        }
    }
}
