using System;
using GameSvr.Scripting;

namespace LomScripts.Recipe.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Recipe/强化青玉腰带.txt
    /// Key：Recipe/强化青玉腰带
    /// </summary>
    public sealed class Recipe________2276f3da : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var recipe = new RecipeDefinition("Recipe/强化青玉腰带")
            {
                Amount = 1,
                Chance = 100,
                Gold = 5000,
            };

            recipe.Ingredients.Add(new RecipeIngredientDefinition("铂金矿", count: 2));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("青玉腰带"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("大骨头", count: 80));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("红线", count: 120));

            registry.Recipes.Register(recipe);
        }
    }
}
