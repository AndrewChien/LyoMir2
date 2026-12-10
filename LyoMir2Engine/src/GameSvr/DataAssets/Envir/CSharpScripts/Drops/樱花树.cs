using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/樱花树.txt
    /// Key：Drops/樱花树
    /// </summary>
    public sealed class Drops_樱花树_9b53bf9e : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/樱花树");


            registry.Drops.Register(table);
        }
    }
}
