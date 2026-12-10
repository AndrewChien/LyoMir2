using System;
using GameSvr.Scripting;

namespace LomScripts.Recipe.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Recipe/软玉项链.txt
    /// Key：Recipe/软玉项链
    /// </summary>
    public sealed class Recipe______8cbbfdf7 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var recipe = new RecipeDefinition("Recipe/软玉项链")
            {
                Amount = 1,
                Chance = 100,
                Gold = 5000,
            };

            recipe.Ingredients.Add(new RecipeIngredientDefinition("软玉"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("珍玉项链"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("黑线", count: 10));

            registry.Recipes.Register(recipe);
        }
    }
}
