using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/00Fishing.txt
    /// Key：Drops/00Fishing
    /// </summary>
    public sealed class Drops_00Fishing_f5ea21e1 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/00Fishing");

            table.Drops.Add(DropEntryDefinition.Item(15, "小青花鱼"));
            table.Drops.Add(DropEntryDefinition.Item(85, "花鲈鱼"));
            table.Drops.Add(DropEntryDefinition.Item(20, "青鲤鱼"));
            table.Drops.Add(DropEntryDefinition.Item(30, "鳝鱼"));
            table.Drops.Add(DropEntryDefinition.Item(150, "金枪鱼"));
            table.Drops.Add(DropEntryDefinition.Item(380, "石斑鱼"));
            table.Drops.Add(DropEntryDefinition.Item(320, "河鲀"));
            table.Drops.Add(DropEntryDefinition.Item(65, "青花鱼"));
            table.Drops.Add(DropEntryDefinition.Item(10, "虾虎鱼"));
            table.Drops.Add(DropEntryDefinition.Item(80, "小虾虎鱼"));
            table.Drops.Add(DropEntryDefinition.Item(150, "大秋刀鱼"));
            table.Drops.Add(DropEntryDefinition.Item(150, "秋刀鱼"));
            table.Drops.Add(DropEntryDefinition.Item(50, "小秋刀鱼"));
            table.Drops.Add(DropEntryDefinition.Item(50, "大鲇鱼"));
            table.Drops.Add(DropEntryDefinition.Item(40, "鲇鱼"));
            table.Drops.Add(DropEntryDefinition.Item(20, "小鲇鱼"));
            table.Drops.Add(DropEntryDefinition.Item(120, "大江鼠鱼"));
            table.Drops.Add(DropEntryDefinition.Item(60, "江鼠鱼"));
            table.Drops.Add(DropEntryDefinition.Item(20, "小江鼠鱼"));
            table.Drops.Add(DropEntryDefinition.Item(360, "鳙鱼"));
            table.Drops.Add(DropEntryDefinition.Item(30, "鲫鱼"));
            table.Drops.Add(DropEntryDefinition.Item(220, "金鱼"));
            table.Drops.Add(DropEntryDefinition.Item(250, "锦鲤"));
            table.Drops.Add(DropEntryDefinition.Item(50, "黄姑鱼"));
            table.Drops.Add(DropEntryDefinition.Item(400, "线纹鳗鲶"));
            table.Drops.Add(DropEntryDefinition.Item(300, "鳗鱼"));
            table.Drops.Add(DropEntryDefinition.Item(750, "短尾大眼鲷"));
            table.Drops.Add(DropEntryDefinition.Item(150, "遮目鱼"));
            table.Drops.Add(DropEntryDefinition.Item(180, "沙尖鱼"));
            table.Drops.Add(DropEntryDefinition.Item(750, "云纹石斑鱼"));
            table.Drops.Add(DropEntryDefinition.Item(600, "须鲨"));
            table.Drops.Add(DropEntryDefinition.Item(500, "龙虾"));
            table.Drops.Add(DropEntryDefinition.Item(5000, "金条"));
            table.Drops.Add(DropEntryDefinition.Item(10000, "金砖"));

            registry.Drops.Register(table);
        }
    }
}
