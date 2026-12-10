using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/变异宠物狐.txt
    /// Key：Drops/变异宠物狐
    /// </summary>
    public sealed class Drops_变异宠物狐_f0634822 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/变异宠物狐");


            registry.Drops.Register(table);
        }
    }
}
