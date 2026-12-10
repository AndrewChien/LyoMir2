using System;
using GameSvr.Scripting;

namespace LomScripts.Recipe.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Recipe/青玉鞋.txt
    /// Key：Recipe/青玉鞋
    /// </summary>
    public sealed class Recipe_____aaf520c4 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var recipe = new RecipeDefinition("Recipe/青玉鞋")
            {
                Amount = 1,
                Chance = 100,
                Gold = 5000,
            };

            recipe.Ingredients.Add(new RecipeIngredientDefinition("铂金矿"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("紫绸靴"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("红线", count: 15));

            registry.Recipes.Register(recipe);
        }
    }
}
