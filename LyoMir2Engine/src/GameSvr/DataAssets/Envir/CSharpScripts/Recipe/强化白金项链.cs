using System;
using GameSvr.Scripting;

namespace LomScripts.Recipe.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Recipe/强化白金项链.txt
    /// Key：Recipe/强化白金项链
    /// </summary>
    public sealed class Recipe________e2ef22cb : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var recipe = new RecipeDefinition("Recipe/强化白金项链")
            {
                Amount = 1,
                Chance = 100,
                Gold = 5000,
            };

            recipe.Ingredients.Add(new RecipeIngredientDefinition("铂金矿", count: 2));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("白金项链"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("大骨头", count: 55));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("白线", count: 80));

            registry.Recipes.Register(recipe);
        }
    }
}
