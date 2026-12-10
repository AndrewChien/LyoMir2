using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/峡谷尼尔道士.txt
    /// Key：Drops/峡谷尼尔道士
    /// </summary>
    public sealed class Drops_峡谷尼尔道士_76b90812 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/峡谷尼尔道士");


            registry.Drops.Register(table);
        }
    }
}
