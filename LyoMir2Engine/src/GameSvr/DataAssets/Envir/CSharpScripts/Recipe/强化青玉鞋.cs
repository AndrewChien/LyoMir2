using System;
using GameSvr.Scripting;

namespace LomScripts.Recipe.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Recipe/强化青玉鞋.txt
    /// Key：Recipe/强化青玉鞋
    /// </summary>
    public sealed class Recipe_______d0405f76 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var recipe = new RecipeDefinition("Recipe/强化青玉鞋")
            {
                Amount = 1,
                Chance = 100,
                Gold = 5000,
            };

            recipe.Ingredients.Add(new RecipeIngredientDefinition("铂金矿", count: 2));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("青玉鞋"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("大骨头", count: 60));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("红线", count: 90));

            registry.Recipes.Register(recipe);
        }
    }
}
