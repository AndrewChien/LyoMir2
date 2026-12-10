using System;
using GameSvr.Scripting;

namespace LomScripts.Recipe.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Recipe/强化红玉环.txt
    /// Key：Recipe/强化红玉环
    /// </summary>
    public sealed class Recipe_______acf65225 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var recipe = new RecipeDefinition("Recipe/强化红玉环")
            {
                Amount = 1,
                Chance = 100,
                Gold = 5000,
            };

            recipe.Ingredients.Add(new RecipeIngredientDefinition("红宝石矿", count: 2));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("红玉环"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("大骨头", count: 40));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("红线", count: 80));

            registry.Recipes.Register(recipe);
        }
    }
}
