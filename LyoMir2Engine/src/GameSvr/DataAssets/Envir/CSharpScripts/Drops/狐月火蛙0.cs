using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/狐月火蛙0.txt
    /// Key：Drops/狐月火蛙0
    /// </summary>
    public sealed class Drops_狐月火蛙0_5112f34e : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/狐月火蛙0");


            registry.Drops.Register(table);
        }
    }
}
