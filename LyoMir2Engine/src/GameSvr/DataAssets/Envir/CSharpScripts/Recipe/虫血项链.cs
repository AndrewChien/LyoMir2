using System;
using GameSvr.Scripting;

namespace LomScripts.Recipe.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Recipe/虫血项链.txt
    /// Key：Recipe/虫血项链
    /// </summary>
    public sealed class Recipe______8297836b : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var recipe = new RecipeDefinition("Recipe/虫血项链")
            {
                Amount = 1,
                Chance = 100,
                Gold = 5000,
            };

            recipe.Ingredients.Add(new RecipeIngredientDefinition("虫眼", count: 20));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("虫血项链"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("银矿"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("蜘蛛网", count: 15));

            registry.Recipes.Register(recipe);
        }
    }
}
