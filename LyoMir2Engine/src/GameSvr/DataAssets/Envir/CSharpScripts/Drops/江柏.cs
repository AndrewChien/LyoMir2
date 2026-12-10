using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/江柏.txt
    /// Key：Drops/江柏
    /// </summary>
    public sealed class Drops_江柏_7bdc55cb : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/江柏");


            registry.Drops.Register(table);
        }
    }
}
