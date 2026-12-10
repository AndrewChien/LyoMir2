using System;
using GameSvr.Scripting;

namespace LomScripts.Recipe.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Recipe/红线.txt
    /// Key：Recipe/红线
    /// </summary>
    public sealed class Recipe____4207734d : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var recipe = new RecipeDefinition("Recipe/红线")
            {
                Amount = 1,
                Chance = 100,
                Gold = 50,
            };

            recipe.Ingredients.Add(new RecipeIngredientDefinition("蜘蛛网", count: 20));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("食人花果实"));

            registry.Recipes.Register(recipe);
        }
    }
}
