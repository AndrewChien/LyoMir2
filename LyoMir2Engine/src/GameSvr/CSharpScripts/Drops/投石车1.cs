using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/投石车1.txt
    /// Key：Drops/投石车1
    /// </summary>
    public sealed class Drops_投石车1_935d6769 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/投石车1");


            registry.Drops.Register(table);
        }
    }
}
