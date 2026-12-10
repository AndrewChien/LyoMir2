using System;
using GameSvr.Scripting;

namespace LomScripts.Recipe.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Recipe/骨锤.txt
    /// Key：Recipe/骨锤
    /// </summary>
    public sealed class Recipe____c09e1352 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var recipe = new RecipeDefinition("Recipe/骨锤")
            {
                Amount = 1,
                Chance = 100,
                Gold = 100,
            };

            recipe.Ingredients.Add(new RecipeIngredientDefinition("黑线", count: 3));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("大骨头"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("铜矿", count: 2));

            registry.Recipes.Register(recipe);
        }
    }
}
