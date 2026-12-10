using System;
using GameSvr.Scripting;

namespace LomScripts.Recipe.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Recipe/灰色毒粉(中).txt
    /// Key：Recipe/灰色毒粉(中)
    /// </summary>
    public sealed class Recipe_________ed88a783 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var recipe = new RecipeDefinition("Recipe/灰色毒粉(中)")
            {
                Amount = 100,
                Chance = 100,
                Gold = 200,
            };

            recipe.Ingredients.Add(new RecipeIngredientDefinition("食人花果实", count: 2));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("毒蜘蛛牙齿", count: 4));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("食人花树叶", count: 8));

            registry.Recipes.Register(recipe);
        }
    }
}
