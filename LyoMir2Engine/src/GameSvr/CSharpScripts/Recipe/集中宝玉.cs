using System;
using GameSvr.Scripting;

namespace LomScripts.Recipe.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Recipe/集中宝玉.txt
    /// Key：Recipe/集中宝玉
    /// </summary>
    public sealed class Recipe______e1da6958 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var recipe = new RecipeDefinition("Recipe/集中宝玉")
            {
                Amount = 1,
                Chance = 100,
                Gold = 5000,
            };

            recipe.Ingredients.Add(new RecipeIngredientDefinition("准确珠"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("金戒指"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("修复油"));

            registry.Recipes.Register(recipe);
        }
    }
}
