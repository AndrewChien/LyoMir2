using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/鸡0.txt
    /// Key：Drops/鸡0
    /// </summary>
    public sealed class Drops_鸡0_e8f9d721 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/鸡0");


            registry.Drops.Register(table);
        }
    }
}
