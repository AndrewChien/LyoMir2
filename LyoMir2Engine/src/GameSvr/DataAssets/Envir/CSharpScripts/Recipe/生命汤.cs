using System;
using GameSvr.Scripting;

namespace LomScripts.Recipe.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Recipe/生命汤.txt
    /// Key：Recipe/生命汤
    /// </summary>
    public sealed class Recipe_____0f8fa49f : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var recipe = new RecipeDefinition("Recipe/生命汤")
            {
                Amount = 1,
                Chance = 100,
                Gold = 100,
            };

            recipe.Ingredients.Add(new RecipeIngredientDefinition("肉"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("人参"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("体力药水"));

            registry.Recipes.Register(recipe);
        }
    }
}
