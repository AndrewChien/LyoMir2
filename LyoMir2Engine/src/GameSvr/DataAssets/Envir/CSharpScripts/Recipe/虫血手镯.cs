using System;
using GameSvr.Scripting;

namespace LomScripts.Recipe.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Recipe/虫血手镯.txt
    /// Key：Recipe/虫血手镯
    /// </summary>
    public sealed class Recipe______6b7ca5cc : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var recipe = new RecipeDefinition("Recipe/虫血手镯")
            {
                Amount = 1,
                Chance = 100,
                Gold = 5000,
            };

            recipe.Ingredients.Add(new RecipeIngredientDefinition("虫腿", count: 15));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("道士手镯"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("银矿"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("蜘蛛网", count: 15));

            registry.Recipes.Register(recipe);
        }
    }
}
