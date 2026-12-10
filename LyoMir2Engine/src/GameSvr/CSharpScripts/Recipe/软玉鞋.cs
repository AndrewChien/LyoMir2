using System;
using GameSvr.Scripting;

namespace LomScripts.Recipe.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Recipe/软玉鞋.txt
    /// Key：Recipe/软玉鞋
    /// </summary>
    public sealed class Recipe_____e1f3b91c : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var recipe = new RecipeDefinition("Recipe/软玉鞋")
            {
                Amount = 1,
                Chance = 100,
                Gold = 5000,
            };

            recipe.Ingredients.Add(new RecipeIngredientDefinition("软玉"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("紫绸靴"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("黑线", count: 15));

            registry.Recipes.Register(recipe);
        }
    }
}
