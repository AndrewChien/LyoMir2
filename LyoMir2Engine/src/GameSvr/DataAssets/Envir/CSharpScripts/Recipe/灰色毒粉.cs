using System;
using GameSvr.Scripting;

namespace LomScripts.Recipe.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Recipe/灰色毒粉.txt
    /// Key：Recipe/灰色毒粉
    /// </summary>
    public sealed class Recipe______901844b0 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var recipe = new RecipeDefinition("Recipe/灰色毒粉")
            {
                Amount = 50,
                Chance = 100,
                Gold = 100,
            };

            recipe.Ingredients.Add(new RecipeIngredientDefinition("食人花果实"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("毒蜘蛛牙齿", count: 2));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("食人花树叶", count: 4));

            registry.Recipes.Register(recipe);
        }
    }
}
