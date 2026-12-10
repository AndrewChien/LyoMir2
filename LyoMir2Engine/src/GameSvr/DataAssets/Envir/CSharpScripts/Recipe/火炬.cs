using System;
using GameSvr.Scripting;

namespace LomScripts.Recipe.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Recipe/火炬.txt
    /// Key：Recipe/火炬
    /// </summary>
    public sealed class Recipe____e5cde160 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var recipe = new RecipeDefinition("Recipe/火炬")
            {
                Amount = 1,
                Chance = 100,
                Gold = 100,
            };

            recipe.Ingredients.Add(new RecipeIngredientDefinition("红线"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("骨头"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("蜡烛"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("修复油"));

            registry.Recipes.Register(recipe);
        }
    }
}
