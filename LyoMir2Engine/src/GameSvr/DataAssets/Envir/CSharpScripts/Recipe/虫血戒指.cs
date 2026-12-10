using System;
using GameSvr.Scripting;

namespace LomScripts.Recipe.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Recipe/虫血戒指.txt
    /// Key：Recipe/虫血戒指
    /// </summary>
    public sealed class Recipe______7031a076 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var recipe = new RecipeDefinition("Recipe/虫血戒指")
            {
                Amount = 1,
                Chance = 100,
                Gold = 5000,
            };

            recipe.Ingredients.Add(new RecipeIngredientDefinition("虫牙", count: 10));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("蛇眼戒指"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("银矿"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("蜘蛛网", count: 15));

            registry.Recipes.Register(recipe);
        }
    }
}
