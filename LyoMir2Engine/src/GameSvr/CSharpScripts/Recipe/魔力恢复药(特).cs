using System;
using GameSvr.Scripting;

namespace LomScripts.Recipe.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Recipe/魔力恢复药(特).txt
    /// Key：Recipe/魔力恢复药(特)
    /// </summary>
    public sealed class Recipe__________3ef517c1 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var recipe = new RecipeDefinition("Recipe/魔力恢复药(特)")
            {
                Amount = 1,
                Chance = 100,
                Gold = 100,
            };

            recipe.Ingredients.Add(new RecipeIngredientDefinition("蘑菇"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("乌木果实"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("魔力恢复药(大)"));

            registry.Recipes.Register(recipe);
        }
    }
}
