using System;
using GameSvr.Scripting;

namespace LomScripts.Recipe.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Recipe/黄色毒粉(中).txt
    /// Key：Recipe/黄色毒粉(中)
    /// </summary>
    public sealed class Recipe_________a59c8b69 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var recipe = new RecipeDefinition("Recipe/黄色毒粉(中)")
            {
                Amount = 100,
                Chance = 100,
                Gold = 200,
            };

            recipe.Ingredients.Add(new RecipeIngredientDefinition("蛆卵", count: 2));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("蝎子尾巴", count: 2));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("食人花树叶", count: 8));

            registry.Recipes.Register(recipe);
        }
    }
}
