using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/冰之内尔术士.txt
    /// Key：Drops/冰之内尔术士
    /// </summary>
    public sealed class Drops_冰之内尔术士_f408dd6e : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/冰之内尔术士");


            registry.Drops.Register(table);
        }
    }
}
