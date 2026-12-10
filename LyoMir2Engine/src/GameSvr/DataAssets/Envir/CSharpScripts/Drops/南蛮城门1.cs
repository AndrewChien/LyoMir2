using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/南蛮城门1.txt
    /// Key：Drops/南蛮城门1
    /// </summary>
    public sealed class Drops_南蛮城门1_39f440bc : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/南蛮城门1");


            registry.Drops.Register(table);
        }
    }
}
