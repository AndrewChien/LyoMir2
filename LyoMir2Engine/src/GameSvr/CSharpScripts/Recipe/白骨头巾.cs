using System;
using GameSvr.Scripting;

namespace LomScripts.Recipe.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Recipe/白骨头巾.txt
    /// Key：Recipe/白骨头巾
    /// </summary>
    public sealed class Recipe______a0006ca6 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var recipe = new RecipeDefinition("Recipe/白骨头巾")
            {
                Amount = 1,
                Chance = 100,
                Gold = 1000,
            };

            recipe.Ingredients.Add(new RecipeIngredientDefinition("骨头", count: 20));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("魔法头盔"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("铜矿"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("蜘蛛网", count: 10));

            registry.Recipes.Register(recipe);
        }
    }
}
