namespace GameSvr
{
    public class TMakeItem
    {
        public string ItemName;
        public int ItemCount;
        public ushort RequiredDura;
        public int RecipeGold = -1;
        public int RecipeChance = 100;
        public int RecipeAmount = 1;
        public int FailDisappear;
        public string[] RecipeTools;
        public int? RequiredLevel;
        public string RequiredGender;
        public string[] RequiredClasses;
        public int[] RequiredFlags;
        public int[] RequiredQuests;
    }
}
