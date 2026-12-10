using System;
using GameSvr.Scripting;

namespace LomScripts.Recipe.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Recipe/缝纫用品.txt
    /// Key：Recipe/缝纫用品
    /// </summary>
    public sealed class Recipe______c15edded : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var recipe = new RecipeDefinition("Recipe/缝纫用品")
            {
                Amount = 1,
                Chance = 100,
                Gold = 100,
            };

            recipe.Ingredients.Add(new RecipeIngredientDefinition("白线", count: 3));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("大骨头"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("铁矿", count: 2));

            registry.Recipes.Register(recipe);
        }
    }
}
