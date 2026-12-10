using System;
using GameSvr.Scripting;

namespace LomScripts.Recipe.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Recipe/青玉环.txt
    /// Key：Recipe/青玉环
    /// </summary>
    public sealed class Recipe_____78ab34b7 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var recipe = new RecipeDefinition("Recipe/青玉环")
            {
                Amount = 1,
                Chance = 100,
                Gold = 5000,
            };

            recipe.Ingredients.Add(new RecipeIngredientDefinition("铂金矿"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("蓝色水晶戒指"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("红线", count: 10));

            registry.Recipes.Register(recipe);
        }
    }
}
