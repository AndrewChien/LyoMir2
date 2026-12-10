using System;
using GameSvr.Scripting;

namespace LomScripts.Recipe.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Recipe/满月8.txt
    /// Key：Recipe/满月8
    /// </summary>
    public sealed class Recipe___8_4e403227 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var recipe = new RecipeDefinition("Recipe/满月8")
            {
                Amount = 1,
                Chance = 30,
                Gold = 450000,
            };

            recipe.Ingredients.Add(new RecipeIngredientDefinition("满月7"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("松饼", count: 30));

            registry.Recipes.Register(recipe);
        }
    }
}
