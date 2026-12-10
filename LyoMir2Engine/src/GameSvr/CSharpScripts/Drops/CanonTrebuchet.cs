using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/CanonTrebuchet.txt
    /// Key：Drops/CanonTrebuchet
    /// </summary>
    public sealed class Drops_CanonTrebuchet_224f0cfe : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/CanonTrebuchet");


            registry.Drops.Register(table);
        }
    }
}
