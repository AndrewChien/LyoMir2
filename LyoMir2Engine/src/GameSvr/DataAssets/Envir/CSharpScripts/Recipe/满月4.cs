using System;
using GameSvr.Scripting;

namespace LomScripts.Recipe.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Recipe/满月4.txt
    /// Key：Recipe/满月4
    /// </summary>
    public sealed class Recipe___4_a5018a6f : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var recipe = new RecipeDefinition("Recipe/满月4")
            {
                Amount = 1,
                Chance = 70,
                Gold = 150000,
            };

            recipe.Ingredients.Add(new RecipeIngredientDefinition("满月3"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("松饼", count: 8));

            registry.Recipes.Register(recipe);
        }
    }
}
