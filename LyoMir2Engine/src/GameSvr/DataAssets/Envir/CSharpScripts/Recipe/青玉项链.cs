using System;
using GameSvr.Scripting;

namespace LomScripts.Recipe.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Recipe/青玉项链.txt
    /// Key：Recipe/青玉项链
    /// </summary>
    public sealed class Recipe______10cc3f4d : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var recipe = new RecipeDefinition("Recipe/青玉项链")
            {
                Amount = 1,
                Chance = 100,
                Gold = 5000,
            };

            recipe.Ingredients.Add(new RecipeIngredientDefinition("铂金矿"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("魔鬼项链"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("红线", count: 10));

            registry.Recipes.Register(recipe);
        }
    }
}
