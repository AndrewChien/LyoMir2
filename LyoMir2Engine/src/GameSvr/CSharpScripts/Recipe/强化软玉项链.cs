using System;
using GameSvr.Scripting;

namespace LomScripts.Recipe.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Recipe/强化软玉项链.txt
    /// Key：Recipe/强化软玉项链
    /// </summary>
    public sealed class Recipe________9285c986 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var recipe = new RecipeDefinition("Recipe/强化软玉项链")
            {
                Amount = 1,
                Chance = 100,
                Gold = 5000,
            };

            recipe.Ingredients.Add(new RecipeIngredientDefinition("软玉", count: 2));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("软玉项链"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("大骨头", count: 55));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("黑线", count: 80));

            registry.Recipes.Register(recipe);
        }
    }
}
