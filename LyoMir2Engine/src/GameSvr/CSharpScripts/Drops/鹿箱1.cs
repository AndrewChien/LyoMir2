using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/鹿箱1.txt
    /// Key：Drops/鹿箱1
    /// </summary>
    public sealed class Drops_鹿箱1_245e754c : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/鹿箱1");


            registry.Drops.Register(table);
        }
    }
}
