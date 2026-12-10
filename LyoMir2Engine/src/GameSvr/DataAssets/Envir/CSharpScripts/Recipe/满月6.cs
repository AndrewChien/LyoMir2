using System;
using GameSvr.Scripting;

namespace LomScripts.Recipe.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Recipe/满月6.txt
    /// Key：Recipe/满月6
    /// </summary>
    public sealed class Recipe___6_1dcfb71c : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var recipe = new RecipeDefinition("Recipe/满月6")
            {
                Amount = 1,
                Chance = 50,
                Gold = 300000,
            };

            recipe.Ingredients.Add(new RecipeIngredientDefinition("满月5"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("松饼", count: 10));

            registry.Recipes.Register(recipe);
        }
    }
}
