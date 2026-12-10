using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/尸王10.txt
    /// Key：Drops/尸王10
    /// </summary>
    public sealed class Drops_尸王10_ee46911d : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/尸王10");


            registry.Drops.Register(table);
        }
    }
}
