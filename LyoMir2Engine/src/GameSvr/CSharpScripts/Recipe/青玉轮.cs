using System;
using GameSvr.Scripting;

namespace LomScripts.Recipe.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Recipe/青玉轮.txt
    /// Key：Recipe/青玉轮
    /// </summary>
    public sealed class Recipe_____1b74e0f4 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var recipe = new RecipeDefinition("Recipe/青玉轮")
            {
                Amount = 1,
                Chance = 100,
                Gold = 5000,
            };

            recipe.Ingredients.Add(new RecipeIngredientDefinition("铂金矿"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("尽力手镯"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("红线", count: 10));

            registry.Recipes.Register(recipe);
        }
    }
}
