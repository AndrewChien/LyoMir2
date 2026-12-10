using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/狐月褐蛙0.txt
    /// Key：Drops/狐月褐蛙0
    /// </summary>
    public sealed class Drops_狐月褐蛙0_256db552 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/狐月褐蛙0");


            registry.Drops.Register(table);
        }
    }
}
