using GameSvr.Scripting;

namespace LomScripts.NameLists.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/NameLists/行会列表
    /// Key：NameLists/行会列表
    /// </summary>
    public sealed class NameList______53c12a2f : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var list = new NameListDefinition("NameLists/行会列表");
            list.Add("六点二十");

            registry.NameLists.Register(list);
        }
    }
}
