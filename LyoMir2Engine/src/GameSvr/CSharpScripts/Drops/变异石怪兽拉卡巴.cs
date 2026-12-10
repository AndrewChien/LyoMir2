using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/变异石怪兽拉卡巴.txt
    /// Key：Drops/变异石怪兽拉卡巴
    /// </summary>
    public sealed class Drops_变异石怪兽拉卡巴_56258fd6 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/变异石怪兽拉卡巴");


            registry.Drops.Register(table);
        }
    }
}
