using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/水之气息.txt
    /// Key：Drops/水之气息
    /// </summary>
    public sealed class Drops_水之气息_3e49a962 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/水之气息");


            registry.Drops.Register(table);
        }
    }
}
