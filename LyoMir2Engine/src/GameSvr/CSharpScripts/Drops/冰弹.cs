using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/冰弹.txt
    /// Key：Drops/冰弹
    /// </summary>
    public sealed class Drops_冰弹_1ca2c909 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/冰弹");


            registry.Drops.Register(table);
        }
    }
}
