using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/强壮洞窟玄武.txt
    /// Key：Drops/强壮洞窟玄武
    /// </summary>
    public sealed class Drops_强壮洞窟玄武_0806b283 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/强壮洞窟玄武");


            registry.Drops.Register(table);
        }
    }
}
