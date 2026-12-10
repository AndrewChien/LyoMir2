using GameSvr.Scripting;

namespace LomScripts.NameLists.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/NameLists/新人公会列表.txt
    /// Key：NameLists/新人公会列表
    /// </summary>
    public sealed class NameList________dc9e2f4a : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var list = new NameListDefinition("NameLists/新人公会列表");
            list.Add("大鼻子");

            registry.NameLists.Register(list);
        }
    }
}
