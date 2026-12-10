using System;
using GameSvr.Scripting;

namespace LomScripts.Recipe.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Recipe/骨斩刀.txt
    /// Key：Recipe/骨斩刀
    /// </summary>
    public sealed class Recipe_____0c7394f1 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var recipe = new RecipeDefinition("Recipe/骨斩刀")
            {
                Amount = 1,
                Chance = 100,
                Gold = 5000,
            };

            recipe.Ingredients.Add(new RecipeIngredientDefinition("骨头", count: 20));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("铁剑"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("铜矿"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("蜘蛛网", count: 10));

            registry.Recipes.Register(recipe);
        }
    }
}
