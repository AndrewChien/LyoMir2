using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/樱桃树0.txt
    /// Key：Drops/樱桃树0
    /// </summary>
    public sealed class Drops_樱桃树0_ff4a6dd2 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/樱桃树0");


            registry.Drops.Register(table);
        }
    }
}
