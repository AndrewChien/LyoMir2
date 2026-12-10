using System;
using GameSvr.Scripting;

namespace LomScripts.Recipe.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Recipe/白龙昇天(机敏)1.txt
    /// Key：Recipe/白龙昇天(机敏)1
    /// </summary>
    public sealed class Recipe_________1_5cc780c4 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var recipe = new RecipeDefinition("Recipe/白龙昇天(机敏)1")
            {
                Amount = 1,
                Chance = 100,
                Gold = 5000,
            };

            recipe.Ingredients.Add(new RecipeIngredientDefinition("白龙昇天(机敏)"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("雪太狼的尖牙"));

            registry.Recipes.Register(recipe);
        }
    }
}
