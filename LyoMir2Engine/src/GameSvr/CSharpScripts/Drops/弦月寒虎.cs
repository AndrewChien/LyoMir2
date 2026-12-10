using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/弦月寒虎.txt
    /// Key：Drops/弦月寒虎
    /// </summary>
    public sealed class Drops_弦月寒虎_03ebaaaf : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/弦月寒虎");


            registry.Drops.Register(table);
        }
    }
}
