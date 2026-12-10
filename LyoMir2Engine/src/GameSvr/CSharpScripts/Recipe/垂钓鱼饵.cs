using System;
using GameSvr.Scripting;

namespace LomScripts.Recipe.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Recipe/垂钓鱼饵.txt
    /// Key：Recipe/垂钓鱼饵
    /// </summary>
    public sealed class Recipe______e754c4ff : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var recipe = new RecipeDefinition("Recipe/垂钓鱼饵")
            {
                Amount = 1,
                Chance = 100,
                Gold = 100,
            };

            recipe.Ingredients.Add(new RecipeIngredientDefinition("虫腿", count: 10));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("虫牙", count: 10));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("虫眼", count: 10));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("虫壳", count: 10));

            registry.Recipes.Register(recipe);
        }
    }
}
