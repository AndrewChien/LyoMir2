using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/业火双刀.txt
    /// Key：Drops/业火双刀
    /// </summary>
    public sealed class Drops_业火双刀_9e511899 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/业火双刀");


            registry.Drops.Register(table);
        }
    }
}
