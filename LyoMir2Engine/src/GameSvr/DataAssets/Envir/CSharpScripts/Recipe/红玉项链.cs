using System;
using GameSvr.Scripting;

namespace LomScripts.Recipe.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Recipe/红玉项链.txt
    /// Key：Recipe/红玉项链
    /// </summary>
    public sealed class Recipe______304651d2 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var recipe = new RecipeDefinition("Recipe/红玉项链")
            {
                Amount = 1,
                Chance = 100,
                Gold = 5000,
            };

            recipe.Ingredients.Add(new RecipeIngredientDefinition("红宝石矿"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("琥珀项链"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("红线", count: 10));

            registry.Recipes.Register(recipe);
        }
    }
}
