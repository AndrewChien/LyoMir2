using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/昆仑石碑兽.txt
    /// Key：Drops/昆仑石碑兽
    /// </summary>
    public sealed class Drops_昆仑石碑兽_2da31b9d : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/昆仑石碑兽");


            registry.Drops.Register(table);
        }
    }
}
