using System;
using GameSvr.Scripting;

namespace LomScripts.Recipe.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Recipe/强化宝玉.txt
    /// Key：Recipe/强化宝玉
    /// </summary>
    public sealed class Recipe______af06b76c : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var recipe = new RecipeDefinition("Recipe/强化宝玉")
            {
                Amount = 1,
                Chance = 100,
                Gold = 5000,
            };

            recipe.Ingredients.Add(new RecipeIngredientDefinition("芷心石(小)"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("金戒指"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("修复油"));

            registry.Recipes.Register(recipe);
        }
    }
}
