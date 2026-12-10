using System;
using GameSvr.Scripting;

namespace LomScripts.Recipe.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Recipe/软玉环.txt
    /// Key：Recipe/软玉环
    /// </summary>
    public sealed class Recipe_____5c3c357b : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var recipe = new RecipeDefinition("Recipe/软玉环")
            {
                Amount = 1,
                Chance = 100,
                Gold = 5000,
            };

            recipe.Ingredients.Add(new RecipeIngredientDefinition("软玉"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("白玉戒指"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("黑线", count: 10));

            registry.Recipes.Register(recipe);
        }
    }
}
