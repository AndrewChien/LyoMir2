using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/狐月刺虫.txt
    /// Key：Drops/狐月刺虫
    /// </summary>
    public sealed class Drops_狐月刺虫_a4376fd4 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/狐月刺虫");


            registry.Drops.Register(table);
        }
    }
}
