using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/蚩尤天王.txt
    /// Key：Drops/蚩尤天王
    /// </summary>
    public sealed class Drops_蚩尤天王_74d81272 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/蚩尤天王");


            registry.Drops.Register(table);
        }
    }
}
