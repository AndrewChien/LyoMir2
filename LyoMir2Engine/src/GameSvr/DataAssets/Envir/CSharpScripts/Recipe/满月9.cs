using System;
using GameSvr.Scripting;

namespace LomScripts.Recipe.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Recipe/满月9.txt
    /// Key：Recipe/满月9
    /// </summary>
    public sealed class Recipe___9_88b8e182 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var recipe = new RecipeDefinition("Recipe/满月9")
            {
                Amount = 1,
                Chance = 20,
                Gold = 450000,
            };

            recipe.Ingredients.Add(new RecipeIngredientDefinition("满月8"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("松饼", count: 30));

            registry.Recipes.Register(recipe);
        }
    }
}
