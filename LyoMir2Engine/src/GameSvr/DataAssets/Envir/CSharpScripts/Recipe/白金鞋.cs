using System;
using GameSvr.Scripting;

namespace LomScripts.Recipe.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Recipe/白金鞋.txt
    /// Key：Recipe/白金鞋
    /// </summary>
    public sealed class Recipe_____3fee209d : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var recipe = new RecipeDefinition("Recipe/白金鞋")
            {
                Amount = 1,
                Chance = 100,
                Gold = 5000,
            };

            recipe.Ingredients.Add(new RecipeIngredientDefinition("铂金矿"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("紫绸靴"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("白线", count: 15));

            registry.Recipes.Register(recipe);
        }
    }
}
