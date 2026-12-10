using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/狐月天珠0.txt
    /// Key：Drops/狐月天珠0
    /// </summary>
    public sealed class Drops_狐月天珠0_1eae939c : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/狐月天珠0");


            registry.Drops.Register(table);
        }
    }
}
