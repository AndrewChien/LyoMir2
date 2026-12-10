using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/变异多头蜥蜴.txt
    /// Key：Drops/变异多头蜥蜴
    /// </summary>
    public sealed class Drops_变异多头蜥蜴_4893eaf0 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/变异多头蜥蜴");


            registry.Drops.Register(table);
        }
    }
}
