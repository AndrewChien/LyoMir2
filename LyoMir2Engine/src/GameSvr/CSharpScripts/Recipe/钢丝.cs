using System;
using GameSvr.Scripting;

namespace LomScripts.Recipe.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Recipe/钢丝.txt
    /// Key：Recipe/钢丝
    /// </summary>
    public sealed class Recipe____2c4f7c9e : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var recipe = new RecipeDefinition("Recipe/钢丝")
            {
                Amount = 1,
                Chance = 100,
                Gold = 1000,
            };

            recipe.Ingredients.Add(new RecipeIngredientDefinition("蜘蛛网", count: 10));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("红线", count: 10));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("黑线", count: 10));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("铁矿"));

            registry.Recipes.Register(recipe);
        }
    }
}
