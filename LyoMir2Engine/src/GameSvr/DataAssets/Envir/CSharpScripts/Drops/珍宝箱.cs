using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/珍宝箱.txt
    /// Key：Drops/珍宝箱
    /// </summary>
    public sealed class Drops_珍宝箱_8d111917 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/珍宝箱");


            registry.Drops.Register(table);
        }
    }
}
