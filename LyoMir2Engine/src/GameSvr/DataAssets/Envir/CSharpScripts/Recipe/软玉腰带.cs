using System;
using GameSvr.Scripting;

namespace LomScripts.Recipe.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Recipe/软玉腰带.txt
    /// Key：Recipe/软玉腰带
    /// </summary>
    public sealed class Recipe______94e77f64 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var recipe = new RecipeDefinition("Recipe/软玉腰带")
            {
                Amount = 1,
                Chance = 100,
                Gold = 5000,
            };

            recipe.Ingredients.Add(new RecipeIngredientDefinition("软玉"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("青铜腰带"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("黑线", count: 15));

            registry.Recipes.Register(recipe);
        }
    }
}
