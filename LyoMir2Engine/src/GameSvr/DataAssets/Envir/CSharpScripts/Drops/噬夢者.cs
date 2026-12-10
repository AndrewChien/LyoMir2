using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/噬夢者.txt
    /// Key：Drops/噬夢者
    /// </summary>
    public sealed class Drops_噬夢者_7625da2c : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/噬夢者");


            registry.Drops.Register(table);
        }
    }
}
