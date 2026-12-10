using System;
using GameSvr.Scripting;

namespace LomScripts.Recipe.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Recipe/红玉鞋.txt
    /// Key：Recipe/红玉鞋
    /// </summary>
    public sealed class Recipe_____13befd7f : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var recipe = new RecipeDefinition("Recipe/红玉鞋")
            {
                Amount = 1,
                Chance = 100,
                Gold = 5000,
            };

            recipe.Ingredients.Add(new RecipeIngredientDefinition("红宝石矿"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("紫绸靴"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("红线", count: 15));

            registry.Recipes.Register(recipe);
        }
    }
}
