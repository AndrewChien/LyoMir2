using System;
using GameSvr.Scripting;

namespace LomScripts.Recipe.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Recipe/软玉轮.txt
    /// Key：Recipe/软玉轮
    /// </summary>
    public sealed class Recipe_____92e6088a : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var recipe = new RecipeDefinition("Recipe/软玉轮")
            {
                Amount = 1,
                Chance = 100,
                Gold = 5000,
            };

            recipe.Ingredients.Add(new RecipeIngredientDefinition("软玉"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("道士手镯"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("黑线", count: 10));

            registry.Recipes.Register(recipe);
        }
    }
}
