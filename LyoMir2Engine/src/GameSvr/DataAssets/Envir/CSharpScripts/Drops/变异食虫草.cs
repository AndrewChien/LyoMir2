using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/变异食虫草.txt
    /// Key：Drops/变异食虫草
    /// </summary>
    public sealed class Drops_变异食虫草_330a23f9 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/变异食虫草");


            registry.Drops.Register(table);
        }
    }
}
