using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/鹿箱.txt
    /// Key：Drops/鹿箱
    /// </summary>
    public sealed class Drops_鹿箱_7719cba4 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/鹿箱");


            registry.Drops.Register(table);
        }
    }
}
