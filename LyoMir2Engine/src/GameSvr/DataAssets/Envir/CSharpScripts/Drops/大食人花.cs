using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/大食人花.txt
    /// Key：Drops/大食人花
    /// </summary>
    public sealed class Drops_大食人花_8a51929a : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/大食人花");


            registry.Drops.Register(table);
        }
    }
}
