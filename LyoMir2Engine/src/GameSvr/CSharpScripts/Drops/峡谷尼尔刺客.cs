using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/峡谷尼尔刺客.txt
    /// Key：Drops/峡谷尼尔刺客
    /// </summary>
    public sealed class Drops_峡谷尼尔刺客_f9cb568d : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/峡谷尼尔刺客");


            registry.Drops.Register(table);
        }
    }
}
