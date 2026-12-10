using System;
using GameSvr.Scripting;

namespace LomScripts.Recipe.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Recipe/满月1.txt
    /// Key：Recipe/满月1
    /// </summary>
    public sealed class Recipe___1_145d948e : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var recipe = new RecipeDefinition("Recipe/满月1")
            {
                Amount = 1,
                Chance = 100,
                Gold = 150000,
            };

            recipe.Ingredients.Add(new RecipeIngredientDefinition("满月0"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("松饼", count: 5));

            registry.Recipes.Register(recipe);
        }
    }
}
