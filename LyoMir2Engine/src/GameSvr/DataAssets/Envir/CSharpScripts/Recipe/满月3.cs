using System;
using GameSvr.Scripting;

namespace LomScripts.Recipe.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Recipe/满月3.txt
    /// Key：Recipe/满月3
    /// </summary>
    public sealed class Recipe___3_9bb1aa05 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var recipe = new RecipeDefinition("Recipe/满月3")
            {
                Amount = 1,
                Chance = 80,
                Gold = 300000,
            };

            recipe.Ingredients.Add(new RecipeIngredientDefinition("满月2"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("松饼", count: 7));

            registry.Recipes.Register(recipe);
        }
    }
}
