using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/峡谷尼尔术士.txt
    /// Key：Drops/峡谷尼尔术士
    /// </summary>
    public sealed class Drops_峡谷尼尔术士_bd1dbf04 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/峡谷尼尔术士");


            registry.Drops.Register(table);
        }
    }
}
