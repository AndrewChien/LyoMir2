using System;
using GameSvr.Scripting;

namespace LomScripts.Recipe.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Recipe/大骨头.txt
    /// Key：Recipe/大骨头
    /// </summary>
    public sealed class Recipe_____408e60a9 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var recipe = new RecipeDefinition("Recipe/大骨头")
            {
                Amount = 1,
                Chance = 100,
                Gold = 50,
            };

            recipe.Ingredients.Add(new RecipeIngredientDefinition("骨头", count: 10));

            registry.Recipes.Register(recipe);
        }
    }
}
