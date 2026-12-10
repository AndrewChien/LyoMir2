using System;
using GameSvr.Scripting;

namespace LomScripts.Recipe.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Recipe/满月5.txt
    /// Key：Recipe/满月5
    /// </summary>
    public sealed class Recipe___5_bc2a5a00 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var recipe = new RecipeDefinition("Recipe/满月5")
            {
                Amount = 1,
                Chance = 60,
                Gold = 150000,
            };

            recipe.Ingredients.Add(new RecipeIngredientDefinition("满月4"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("松饼", count: 9));

            registry.Recipes.Register(recipe);
        }
    }
}
