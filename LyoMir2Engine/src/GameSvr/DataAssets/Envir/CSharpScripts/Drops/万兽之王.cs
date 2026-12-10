using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/万兽之王.txt
    /// Key：Drops/万兽之王
    /// </summary>
    public sealed class Drops_万兽之王_16530318 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/万兽之王");


            registry.Drops.Register(table);
        }
    }
}
