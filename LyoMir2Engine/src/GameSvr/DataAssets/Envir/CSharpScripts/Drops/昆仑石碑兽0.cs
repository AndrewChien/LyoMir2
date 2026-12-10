using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/昆仑石碑兽0.txt
    /// Key：Drops/昆仑石碑兽0
    /// </summary>
    public sealed class Drops_昆仑石碑兽0_6bdd8be0 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/昆仑石碑兽0");


            registry.Drops.Register(table);
        }
    }
}
