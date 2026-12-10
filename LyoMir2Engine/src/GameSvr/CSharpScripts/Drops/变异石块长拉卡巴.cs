using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/变异石块长拉卡巴.txt
    /// Key：Drops/变异石块长拉卡巴
    /// </summary>
    public sealed class Drops_变异石块长拉卡巴_d1836cfa : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/变异石块长拉卡巴");


            registry.Drops.Register(table);
        }
    }
}
