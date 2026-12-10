using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/虎纹毒蛇.txt
    /// Key：Drops/虎纹毒蛇
    /// </summary>
    public sealed class Drops_虎纹毒蛇_ed24d85b : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/虎纹毒蛇");


            registry.Drops.Register(table);
        }
    }
}
