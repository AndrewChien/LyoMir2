using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/不死之狼0.txt
    /// Key：Drops/不死之狼0
    /// </summary>
    public sealed class Drops_不死之狼0_6893d8e5 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/不死之狼0");


            registry.Drops.Register(table);
        }
    }
}
