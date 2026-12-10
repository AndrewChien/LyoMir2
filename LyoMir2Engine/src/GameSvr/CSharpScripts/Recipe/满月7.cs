using System;
using GameSvr.Scripting;

namespace LomScripts.Recipe.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Recipe/满月7.txt
    /// Key：Recipe/满月7
    /// </summary>
    public sealed class Recipe___7_89c64d5f : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var recipe = new RecipeDefinition("Recipe/满月7")
            {
                Amount = 1,
                Chance = 40,
                Gold = 450000,
            };

            recipe.Ingredients.Add(new RecipeIngredientDefinition("满月6"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("松饼", count: 20));

            registry.Recipes.Register(recipe);
        }
    }
}
