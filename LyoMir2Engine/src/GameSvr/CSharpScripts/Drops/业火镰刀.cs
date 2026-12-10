using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/业火镰刀.txt
    /// Key：Drops/业火镰刀
    /// </summary>
    public sealed class Drops_业火镰刀_eadc5241 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/业火镰刀");


            registry.Drops.Register(table);
        }
    }
}
