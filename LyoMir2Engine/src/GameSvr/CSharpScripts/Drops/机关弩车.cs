using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/机关弩车.txt
    /// Key：Drops/机关弩车
    /// </summary>
    public sealed class Drops_机关弩车_d737e5ca : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/机关弩车");


            registry.Drops.Register(table);
        }
    }
}
