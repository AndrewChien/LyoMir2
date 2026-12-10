using System;
using GameSvr.Scripting;

namespace LomScripts.Recipe.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Recipe/白线.txt
    /// Key：Recipe/白线
    /// </summary>
    public sealed class Recipe____e51cdd40 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var recipe = new RecipeDefinition("Recipe/白线")
            {
                Amount = 1,
                Chance = 100,
                Gold = 500,
            };

            recipe.Ingredients.Add(new RecipeIngredientDefinition("蜘蛛网", count: 20));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("蘑菇"));

            registry.Recipes.Register(recipe);
        }
    }
}
