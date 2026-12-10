using System;
using GameSvr.Scripting;

namespace LomScripts.Recipe.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Recipe/白骨甲(男).txt
    /// Key：Recipe/白骨甲(男)
    /// </summary>
    public sealed class Recipe________85e45832 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var recipe = new RecipeDefinition("Recipe/白骨甲(男)")
            {
                Amount = 1,
                Chance = 98,
                Gold = 1000,
            };

            recipe.Ingredients.Add(new RecipeIngredientDefinition("骨头", count: 20));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("轻型盔甲(男)"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("铜矿"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("蜘蛛网", count: 20));

            registry.Recipes.Register(recipe);
        }
    }
}
