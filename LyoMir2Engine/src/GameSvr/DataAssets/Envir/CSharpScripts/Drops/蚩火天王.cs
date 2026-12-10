using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/蚩火天王.txt
    /// Key：Drops/蚩火天王
    /// </summary>
    public sealed class Drops_蚩火天王_43458438 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/蚩火天王");


            registry.Drops.Register(table);
        }
    }
}
