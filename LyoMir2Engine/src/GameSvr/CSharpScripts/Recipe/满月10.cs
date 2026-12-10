using System;
using GameSvr.Scripting;

namespace LomScripts.Recipe.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Recipe/满月10.txt
    /// Key：Recipe/满月10
    /// </summary>
    public sealed class Recipe___10_6ad393f0 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var recipe = new RecipeDefinition("Recipe/满月10")
            {
                Amount = 1,
                Chance = 10,
                Gold = 900000,
            };

            recipe.Ingredients.Add(new RecipeIngredientDefinition("满月9"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("松饼", count: 30));

            registry.Recipes.Register(recipe);
        }
    }
}
