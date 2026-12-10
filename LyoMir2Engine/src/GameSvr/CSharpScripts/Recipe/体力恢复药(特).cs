using System;
using GameSvr.Scripting;

namespace LomScripts.Recipe.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Recipe/体力恢复药(特).txt
    /// Key：Recipe/体力恢复药(特)
    /// </summary>
    public sealed class Recipe__________7f904dc3 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var recipe = new RecipeDefinition("Recipe/体力恢复药(特)")
            {
                Amount = 1,
                Chance = 100,
                Gold = 100,
            };

            recipe.Ingredients.Add(new RecipeIngredientDefinition("乌木果实"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("食人花树叶"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("体力恢复药(大)"));

            registry.Recipes.Register(recipe);
        }
    }
}
